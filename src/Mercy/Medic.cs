using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.HealthSystem;
using EFT.Interactive;
using EFT.InventoryLogic;
using UnityEngine;

namespace Mercy
{
    // 1.1.0: a prisoner treats his own wounds: told to (Patch yourself up), or with meds you drop
    // near him (he decides for himself whether to take them).
    //
    // Game facts (0.16.9, code): only the AI's own HealNode calls BotFirstAid / BotSurgicalKit, so under
    // our layer a held man never heals. Their callbacks also run WeaponManager.Selector.TakePrevWeapon()
    // (a slung gun into a prisoner's hands), so we don't call them: we ask for the meds in hands
    // ourselves (Player.SetInHands(Meds, EBodyPart, variant, cb), as BotFirstAid.ApplyToSelf does),
    // and when the game reports the use (SetOnUsedCallback, also on failure) we empty his hands
    // (Arsenal.EmptyHands) and raise his arms again.
    //
    // Stages (SurrenderState.Treat): Fetch (walking to meds you dropped, SurrenderLogic.FetchMeds),
    // Taking (the pick-up transaction), Lowering (arms coming down, hands empty), Applying (the game's
    // meds animation), Stowing (hands emptied). Leaving HandsUp (shot, bolt, let go) aborts.
    internal static class Medic
    {
        private static readonly EBodyPart[] Parts =
        {
            EBodyPart.Head, EBodyPart.Chest, EBodyPart.Stomach,
            EBodyPart.LeftArm, EBodyPart.RightArm, EBodyPart.LeftLeg, EBodyPart.RightLeg
        };
        private static readonly List<Meds> Kit = new List<Meds>(16);
        private static readonly Il2CppSystem.Collections.Generic.List<Meds> Found = new Il2CppSystem.Collections.Generic.List<Meds>(16);
        private static readonly List<Meds> One = new List<Meds>(1);
        private static readonly int LootMask = LayerMask.GetMask("Interactive", "Loot");
        private static readonly Il2CppReferenceArray<Collider> Hits = new Il2CppReferenceArray<Collider>(256);
        private static readonly HashSet<LootItem> Seen = new HashSet<LootItem>();

        private const float LookRadius = 3.5f;     // meds this close to him are "dropped for him"
        private const float GiverRange = 5f;       // ... if you were this close when they appeared
        private const float RethinkSeconds = 20f;  // a refusal is weighed again after this
        private const float StowLimit = 3f;

        // Bandages, tourniquets, splints, kits, surgical kits. Not painkillers or stims: those
        // "apply" to any part (BaseHealthController.TryGetBodyPartToApply) and treat nothing here.
        internal static bool Treats(Meds m) => m is MedKit || m is Medical;

        internal static void Reset(SurrenderState s)
        {
            s.TreatToken++;
            s.Treat = TreatStage.None;
            s.TreatItem = null;
            s.TreatNeed = null;
            s.TreatYours = false;
            s.Treated = false;
            s.MedsKnown.Clear();
            s.MedsRethink.Clear();
            s.MedsScanned = false;
            s.MedsDecideAt = -1f;
            s.MedsSpotted = null;
        }

        // ---- what he needs ----------------------------------------------------------------

        // pass 0 heavy bleeding, 1 bleeding, 2 fracture, 3 wounded (< 70 %), 4 destroyed limb.
        private static string NeedAt(IHealthController h, EBodyPart part, int pass, float woundBelow)
        {
            switch (pass)
            {
                case 0: return h.FindExistingEffect<IHeavyBleeding>(part) != null ? "heavy bleeding" : null;
                case 1: return h.FindExistingEffect<ILightBleeding>(part) != null ? "bleeding" : null;
                case 2: return h.FindExistingEffect<IFracture>(part) != null ? "fracture" : null;
                case 3:
                {
                    if (h.IsBodyPartDestroyed(part)) return null;
                    ValueStruct v = h.GetBodyPartHealth(part);
                    return v.Maximum > 0f && v.Current / v.Maximum < woundBelow ? "wounds" : null;
                }
                default: return h.IsBodyPartDestroyed(part) ? "destroyed limb" : null;
            }
        }

        // The worst need that one of these items treats (head and chest first within each kind).
        private static bool Pick(Player bot, List<Meds> items, out Meds item, out EBodyPart part, out string need, out bool anyNeed, float woundBelow = 0.7f, List<Item> skip = null)
        {
            item = null; part = EBodyPart.Common; need = null; anyNeed = false;
            IHealthController h = bot?.HealthController;
            if (h == null || !h.IsAlive) return false;
            for (int pass = 0; pass < 5; pass++)
            {
                foreach (EBodyPart p in Parts)
                {
                    string n = NeedAt(h, p, pass, woundBelow);
                    if (n == null) continue;
                    anyNeed = true;
                    foreach (Meds m in items)
                    {
                        if (m == null || (skip != null && skip.Contains(m)) || !Treats(m) || !Cures(m, pass) || !h.CanApplyItem(m, p)) continue;
                        item = m; part = p; need = n;
                        return true;
                    }
                }
            }
            return false;
        }

        // CanApplyItem passes an AI-2 on a bleeding leg (it restores the leg's HP), but it
        // doesn't stop the bleed: the item must list the effect itself (template DamageEffects).
        private static bool Cures(Meds m, int pass)
        {
            EDamageEffectType type;
            switch (pass)
            {
                case 0: type = EDamageEffectType.HeavyBleeding; break;
                case 1: type = EDamageEffectType.LightBleeding; break;
                case 2: type = EDamageEffectType.Fracture; break;
                case 4: type = EDamageEffectType.DestroyedPart; break;
                default: return true;   // wounds: HP, which CanApplyItem checks
            }
            try { return m.GetItemComponent<HealthEffectsComponent>()?.DamageEffects?.ContainsKey(type) == true; }
            catch { return false; }
        }

        private static void HisKit(Player bot)
        {
            Kit.Clear();
            // The game fills an IL2CPP list; ours is a managed copy of it.
            Found.Clear();
            bot.InventoryController?.GetAcceptableItemsNonAlloc<Meds>(BotMedecine.anySlots, Found.Cast<Il2CppSystem.Collections.Generic.IList<Meds>>());
            for (int i = 0; i < Found.Count; i++) Kit.Add(Found[i]);
            Found.Clear();
        }

        private static bool HandsFree(SurrenderState s) =>
            !s.DropPending && !s.HandsPending && !s.DrawPending && s.DropQueue.Count == 0 && Arsenal.HandsEmpty(s.Bot);

        // The menu's reason (null: available). 4x a second while the menu is open.
        internal static string Unavailable(SurrenderState s)
        {
            if (s.Treating) return "Treating wounds";
            if (!HandsFree(s)) return "Hands busy";
            HisKit(s.Bot);
            bool ok = Pick(s.Bot, Kit, out _, out _, out _, out bool anyNeed);
            Kit.Clear();
            if (ok) return null;
            return anyNeed ? "No meds for it" : "Nothing to treat";
        }

        // ---- treatment ------------------------------------------------------------------

        // Patch yourself up (only: null) or the meds he just picked up (yours).
        internal static string Request(SurrenderState s, Meds only, bool yours, out bool ok)
        {
            ok = false;
            if (s.Treating && s.Treat != TreatStage.Taking) return $"{s.Name} is already treating his wounds";
            if (!HandsFree(s)) return $"{s.Name}'s hands are busy";
            List<Meds> items;
            if (only != null) { One.Clear(); One.Add(only); items = One; }
            else { HisKit(s.Bot); items = Kit; }
            bool found = Pick(s.Bot, items, out Meds item, out EBodyPart part, out string need, out bool anyNeed);
            Kit.Clear(); One.Clear();
            if (!found)
            {
                s.Treat = TreatStage.None;
                return anyNeed ? $"{s.Name} has nothing that treats his wounds" : $"{s.Name} has nothing to treat";
            }
            float now = Time.time;
            s.TreatToken++;
            s.Treat = TreatStage.Lowering;
            s.TreatItem = item;
            s.TreatPart = part;
            s.TreatNeed = need;
            s.TreatYours = yours;
            s.TreatStageSince = now;
            s.TreatUntil = now + 30f + UseTime(item);
            s.ComplyUntil = UMath.Max(s.ComplyUntil, s.TreatUntil);
            s.LowerArms(Settings.LowerSeconds.Value);
            ok = true;
            if (Settings.LogDecisions.Value)
                MercyPlugin.Log.LogInfo($"{s.Name}: treats his {need} ({part}) with {(yours ? "your " : "his ")}{Name(item)}; arms down first");
            return $"{s.Name} treats his {need} ({Part(part)})";
        }

        private static float UseTime(Meds m)
        {
            try { return UMath.Clamp(m.GetItemComponent<HealthEffectsComponent>()?.UseTime ?? 5f, 1f, 30f); }
            catch { return 5f; }
        }

        // 2026-12-11 (Joel: Patch up should heal as much as he can): an ally's next treatment, worst
        // first, wounds topped up to 95 % (not the 70 % a prisoner stops at), destroyed limbs last.
        internal static bool PickForAlly(Player bot, List<Item> skip, out Meds item, out EBodyPart part, out string need, out bool anyNeed)
        {
            HisKit(bot);
            bool ok = Pick(bot, Kit, out item, out part, out need, out anyNeed, 0.95f, skip);
            Kit.Clear();
            return ok;
        }

        internal static float UseSeconds(Meds m) => UseTime(m);

        internal static string PartName(EBodyPart p) => Part(p);

        internal static string Name(Item it) => it?.ShortName?.Localized() ?? "meds";

        private static string Part(EBodyPart p)
        {
            switch (p)
            {
                case EBodyPart.LeftArm: return "left arm";
                case EBodyPart.RightArm: return "right arm";
                case EBodyPart.LeftLeg: return "left leg";
                case EBodyPart.RightLeg: return "right leg";
                default: return p.ToString().ToLowerInvariant();
            }
        }

        // SurrenderRegistry.Tick, every frame, before the arms move.
        internal static void Update(SurrenderState s)
        {
            if (!s.Treating) return;
            if (s.Dead || s.Bot == null || s.Phase != Phase.HandsUp) { Abort(s, $"now {s.Phase}"); return; }
            if (s.Treat == TreatStage.Fetch) return;   // the layer walks him there (SurrenderLogic.FetchMeds)
            float now = Time.time;
            // His arms stay down until the meds are away (nothing else raises them meanwhile).
            if (s.ArmsUp) s.ArmsUp = false;
            if (now > s.TreatUntil && s.Treat != TreatStage.Stowing) { Stow(s, "took too long"); return; }
            switch (s.Treat)
            {
                case TreatStage.Taking:
                    if (now - s.TreatStageSince > 5f) Abort(s, "the pick-up never finished");
                    break;
                case TreatStage.Lowering:
                    if (s.Progress > 0f || !HandsFree(s)) break;
                    Apply(s);
                    break;
                case TreatStage.Stowing:
                    if (Arsenal.HandsEmpty(s.Bot) || now - s.TreatStageSince > StowLimit) Done(s);
                    break;
            }
        }

        private static void Apply(SurrenderState s)
        {
            Meds item = s.TreatItem;
            IHealthController h = s.Bot.HealthController;
            // Still his, still needed (a bandage may have stopped the bleed meanwhile)?
            string why = null;
            if (item == null) why = "the meds are gone";
            else if (!Carried(s.Bot, item)) why = $"the {Name(item)} isn't on him any more ({Where(item)})";
            else if (!h.CanApplyItem(item, s.TreatPart))
            {
                // Vanilla BotFirstAid.TryApplyToCurrentPart skips CanApplyItem while the bot
                // bleeds (IsBleeding || CanApplyItem); do the same and let SetInHands decide.
                bool bleed = s.TreatNeed == "heavy bleeding" || s.TreatNeed == "bleeding";
                string no = GameNo(s.Bot, item, s.TreatPart);
                if (bleed) MercyPlugin.Log.LogInfo($"{s.Name}: CanApplyItem said no for the {Name(item)} ({no}); bleeding, so tried anyway as the game's own bots do");
                else why = $"the game won't apply the {Name(item)} to his {Part(s.TreatPart)}: {no}";
            }
            if (why != null)
            {
                Abort(s, why);
                return;
            }
            int token = ++s.TreatToken;
            s.Treat = TreatStage.Applying;
            s.TreatStageSince = Time.time;
            int variant = 0;
            try { variant = item.GetRandomAnimationVariant(); } catch { }
            MercyPlugin.Try("meds in hands", () =>
                s.Bot.SetInHands(item, s.TreatPart, variant, r => MercyPlugin.Try("meds ready", () => OnInHands(s, token, r))));
        }

        private static bool Carried(Player bot, Item item)
        {
            // Not GetRootItem: it only climbs MERGED containers (GetAllParentItemsAndSelf onlyMerged),
            // so a splint in a pocket grid returns itself. IsChildOf walks every container.
            try { return item.CurrentAddress.IsChildOf(bot.InventoryController?.Inventory?.Equipment); }
            catch { return false; }
        }

        private static string Where(Item item)
        {
            try { return $"in {item.CurrentAddress?.Container?.ParentItem?.ShortName?.Localized() ?? "nothing"}"; }
            catch { return "location unknown"; }
        }

        // Why CanApplyItem said no (BaseHealthController.ReadyToApplyItem, then the part check).
        private static string GameNo(Player bot, Item item, EBodyPart part)
        {
            try
            {
                // BaseHealthController<T> is generic: read ReadyToApplyItem's two conditions directly.
                IHealthController h = bot.HealthController;
                bool medEffect = h.FindExistingEffect<IMedEffect>() != null;
                bool handsAction = bot.InventoryController?.HasAnyHandsAction() == true;
                if (medEffect || handsAction)
                    return $"busy (meds effect already active: {medEffect}, hands action under way: {handsAction})";
                return "nothing on that part it treats now";
            }
            catch (System.Exception e) { return $"check threw {e.GetType().Name}"; }
        }

        private static bool Current(SurrenderState s, int token) =>
            !s.Dead && s.Bot != null && s.TreatToken == token && SurrenderRegistry.TryGet(s.Bot, out SurrenderState now) && now == s;

        private static void OnInHands(SurrenderState s, int token, Result<IMedsController> r)
        {
            if (!Current(s, token)) return;
            if (!r.Succeed || r.Value == null) { Stow(s, $"the game refused the meds ({(r.Succeed ? "no meds controller" : r.Error)})"); return; }
            r.Value.SetOnUsedCallback(_ => MercyPlugin.Try("meds used", () => OnUsed(s, token)));
        }

        private static void OnUsed(SurrenderState s, int token)
        {
            if (!Current(s, token)) return;
            bool yours = s.TreatYours;
            if (yours)
            {
                s.Treated = true;
                SurrenderRegistry.HistoryOf(s.Bot).TreatedByYou = true;
            }
            if (Settings.LogDecisions.Value)
                MercyPlugin.Log.LogInfo($"{s.Name}: treated his {s.TreatNeed} ({s.TreatPart}){(yours ? " with your meds" : "")}");
            if (s.OrderByHuman || yours) OrderMenu.Notify($"{s.Name} treated his {s.TreatNeed}", NoteKind.Success);
            Stow(s, null);
        }

        // Hands emptied (the finished MedsController stays in his hands otherwise), then arms up.
        private static void Stow(SurrenderState s, string why)
        {
            s.TreatToken++;
            s.Treat = TreatStage.Stowing;
            s.TreatStageSince = Time.time;
            if (why != null) MercyPlugin.Log.LogInfo($"{s.Name}: treatment ended: {why} ({Arsenal.DescribeHands(s.Bot)})");
            if (!Arsenal.HandsEmpty(s.Bot))
                MercyPlugin.Try("put meds away", () => Arsenal.EmptyHands(s.Bot, null, null, null));
        }

        private static void Done(SurrenderState s)
        {
            if (!Arsenal.HandsEmpty(s.Bot))
                MercyPlugin.Log.LogInfo($"{s.Name}: hands not empty after treatment ({Arsenal.DescribeHands(s.Bot)}); the usual drop takes it");
            Meds item = s.TreatItem;
            bool yours = s.TreatYours;
            s.Treat = TreatStage.None;
            s.TreatItem = null;
            s.TreatYours = false;
            if (Trusts(s)) s.ComplyUntil = UMath.Max(s.ComplyUntil, Time.time + 10f);
            // Anything still in his hands goes the usual way (CheckDrop) before the arms rise.
            if (!Arsenal.HandsEmpty(s.Bot) && !s.DropPending) SurrenderRegistry.StartDrop(s);
            else if (yours && item != null && Carried(s.Bot, item))
            {
                // Your meds with uses left: on to the next thing they treat, else back to you.
                string note = Request(s, item, true, out bool again);
                if (again) return;
                GiveBack(s, item, note);
            }
            s.RaiseArms();
        }

        // Joel 2026-12-10: meds you gave him that he didn't use up go back to you (dropped at his feet).
        internal static void GiveBack(SurrenderState s, Item item, string why)
        {
            if (item == null || s?.Bot == null || !Carried(s.Bot, item)) return;
            MercyPlugin.Log.LogInfo($"{s.Name}: drops your {Name(item)} back ({why})");
            MercyPlugin.Try("meds back", () => Arsenal.Drop(s.Bot, item));
        }

        internal static void Abort(SurrenderState s, string why)
        {
            if (!s.Treating) return;
            bool raise = s.Phase == Phase.HandsUp && s.Treat != TreatStage.Fetch;
            if (Settings.LogDecisions.Value) MercyPlugin.Log.LogInfo($"{s.Name}: stops treating ({why})");
            Meds item = s.TreatItem;
            bool yours = s.TreatYours && s.Treat != TreatStage.Fetch && s.Treat != TreatStage.Taking;
            s.TreatToken++;
            s.Treat = TreatStage.None;
            s.TreatItem = null;
            s.TreatYours = false;
            if (yours && Arsenal.HandsEmpty(s.Bot)) GiveBack(s, item, why);
            if (raise && !Arsenal.HandsEmpty(s.Bot)) Stow(s, null);
            else if (raise) s.RaiseArms();
        }

        // ---- trust --------------------------------------------------------------------

        internal static bool Trusts(SurrenderState s) =>
            Settings.TreatedTrust.Value && s?.Bot != null && (s.Treated || SurrenderRegistry.HistoryOf(s.Bot).TreatedByYou);

        // ---- meds you drop ----------------------------------------------------------------

        // From the layer's checks while he holds his hands up (about once a second). Only meds that
        // appeared after he gave up while you were close: what lay there before is known (MedsKnown).
        internal static void LookForMeds(SurrenderState s, Player captor, float dist)
        {
            float now = Time.time;
            if (!Settings.TakeDroppedMeds.Value || s.Treating || now < s.NextMedsLook || s.Bot == null) return;
            s.NextMedsLook = now + 1f;
            bool youNear = Perception.Alive(captor) && !captor.IsAI && dist <= GiverRange;
            Vector3 centre = s.Bot.Position;
            int n = Physics.OverlapSphereNonAlloc(centre, LookRadius, Hits, LootMask, QueryTriggerInteraction.Ignore);
            LootItem spotted = null;
            Seen.Clear();
            try
            {
                for (int i = 0; i < n; i++)
                {
                    LootItem loot = Hits[i] != null ? Arsenal.OwnerOfCollider(Hits[i]) as LootItem : null;   // cached per collider (Arsenal)
                    if (loot == null || !Seen.Add(loot) || !(loot.Item is Meds m) || !Treats(m)) continue;
                    if (!s.MedsScanned || (!youNear && !s.MedsKnown.Contains(m))) { s.MedsKnown.Add(m); continue; }
                    if (m == s.MedsSpotted) { spotted = loot; continue; }
                    if (!s.MedsKnown.Contains(m))
                    {
                        s.MedsKnown.Add(m);
                        if (s.MedsSpotted == null)
                        {
                            s.MedsSpotted = m;
                            s.MedsAt = loot.transform.position;
                            s.MedsDecideAt = now + s.NoticeDelay();
                            if (Settings.VerboseLogs.Value) MercyPlugin.Log.LogInfo($"{s.Name}: sees the {Name(m)} you dropped ({Perception.Flat(centre, s.MedsAt):0.0} m)");
                        }
                        continue;
                    }
                    // Turned down earlier: weighed again later, if it is still there and you are close.
                    if (s.MedsSpotted == null && youNear && s.MedsRethink.TryGetValue(m, out float at) && now >= at)
                    {
                        s.MedsRethink.Remove(m);
                        s.MedsSpotted = m;
                        s.MedsAt = loot.transform.position;
                        s.MedsDecideAt = now;
                        spotted = loot;
                    }
                }
                s.MedsScanned = true;
                if (s.MedsSpotted == null || now < s.MedsDecideAt) return;
                Meds item = s.MedsSpotted as Meds;
                s.MedsSpotted = null;
                if (spotted == null && !StillLoose(item, s.MedsAt)) return;
                Decide(s, item, captor);
            }
            finally { Seen.Clear(); Il2CppHelpers.Clear(Hits, n); }
        }

        private static bool StillLoose(Item item, Vector3 near)
        {
            if (item == null) return false;
            int n = Physics.OverlapSphereNonAlloc(near, 1f, Hits, LootMask, QueryTriggerInteraction.Ignore);
            try
            {
                for (int i = 0; i < n; i++)
                {
                    LootItem loot = Hits[i] != null ? Arsenal.OwnerOfCollider(Hits[i]) as LootItem : null;   // cached per collider (Arsenal)
                    if (loot != null && loot.Item == item) return true;
                }
                return false;
            }
            finally { Il2CppHelpers.Clear(Hits, n); }
        }

        private static void Decide(SurrenderState s, Meds item, Player captor)
        {
            One.Clear(); One.Add(item);
            bool useful = Pick(s.Bot, One, out _, out _, out string need, out _);
            One.Clear();
            if (!useful)
            {
                if (Settings.LogDecisions.Value) MercyPlugin.Log.LogInfo($"{s.Name}: the {Name(item)} you dropped treats nothing he has; leaves it");
                return;
            }
            if (!HandsFree(s) || s.Gesture != GestureKind.None) { s.MedsRethink[item] = Time.time + 3f; return; }
            InventoryController ic = s.Bot.InventoryController;
            if (ic == null || (ic.FindSlotToPickUp(item) == null && ic.FindGridToPickUp(item) == null))
            {
                if (Settings.LogDecisions.Value) MercyPlugin.Log.LogInfo($"{s.Name}: would take the {Name(item)}, but has no room for it");
                OrderMenu.Notify($"{s.Name} has no room for the {Name(item)}", NoteKind.Error);
                Voice.Say(s, VoiceEvent.Refuse);
                return;
            }
            IHealthController h = s.Bot.HealthController;
            bool heavy = h.FindExistingEffect<IHeavyBleeding>() != null;
            bool bleed = heavy || h.FindExistingEffect<ILightBleeding>() != null;
            float chance = UMath.Clamp01((0.3f + 0.6f * s.Injury + (heavy ? 0.3f : bleed ? 0.15f : 0f)) * UMath.Lerp(1.25f, 0.6f, UMath.Clamp01(s.Nerve)));
            float roll = Dice.Value;
            bool takes = roll < chance;
            if (Settings.LogDecisions.Value)
                MercyPlugin.Log.LogInfo($"{s.Name}: weighs the {Name(item)} you dropped for his {need}: injury {s.Injury:0.00}{(heavy ? ", heavy bleeding" : bleed ? ", bleeding" : "")}, nerve {s.Nerve:0.00}; chance {chance:0.00}, roll {roll:0.00} -> {(takes ? "takes it" : "leaves it for now")}");
            if (!takes)
            {
                s.MedsRethink[item] = Time.time + RethinkSeconds;
                Voice.Say(s, VoiceEvent.Refuse);
                return;
            }
            float now = Time.time;
            s.TreatToken++;
            s.Treat = TreatStage.Fetch;
            s.TreatItem = item;
            s.TreatYours = true;
            s.TreatNeed = need;
            s.TreatStageSince = now;
            s.TreatUntil = now + 6f + Perception.Flat(s.Bot.Position, s.MedsAt) / 0.8f;
            s.ComplyUntil = UMath.Max(s.ComplyUntil, s.TreatUntil + 30f);
            // He gets up for it; following or walking somewhere ends (he waits where he treats).
            if (s.Order == Order.Kneel || s.Order == Order.Follow || s.Order == Order.MoveThere) s.Order = Order.None;
            Gestures.Cancel(s, "going for the meds");
            OrderMenu.Notify($"{s.Name} takes the {Name(item)}", NoteKind.Success);
            Voice.Say(s, VoiceEvent.Acknowledge);
        }

        // SurrenderLogic.FetchMeds, standing by it: into his pockets (the game's own placement, as
        // a bot's pick-up: an empty slot that takes it, else grid space), then the treatment.
        internal static void PickUp(SurrenderState s)
        {
            Meds item = s.TreatItem;
            if (item == null || !StillLoose(item, s.MedsAt)) { Abort(s, "the meds are gone"); return; }
            InventoryController ic = s.Bot.InventoryController;
            ItemAddress to = ic.FindSlotToPickUp(item) ?? (ItemAddress)ic.FindGridToPickUp(item);
            if (to == null) { Abort(s, "no room for them"); return; }
            var move = ItemManipulator.Move(item, to, ic, true);
            if (move.Failed) { Abort(s, "the game refused the pick-up"); return; }
            int token = ++s.TreatToken;
            s.Treat = TreatStage.Taking;
            s.TreatStageSince = Time.time;
            ic.TryRunNetworkTransaction(move, result => MercyPlugin.Try("meds picked up", () =>
            {
                if (!Current(s, token)) return;
                if (!result.Succeed) { Abort(s, "pick-up failed"); return; }
                if (Settings.LogDecisions.Value) MercyPlugin.Log.LogInfo($"{s.Name}: picked up the {Name(item)}");
                string note = Request(s, item, true, out bool ok);
                if (!ok) { s.Treat = TreatStage.None; MercyPlugin.Log.LogInfo($"{s.Name}: took the {Name(item)} but doesn't use it ({note})"); GiveBack(s, item, "doesn't use it"); s.RaiseArms(); }
            }));
        }
    }
}
