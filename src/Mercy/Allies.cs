using Il2CppInterop.Runtime.InteropTypes.Arrays;
using System.Collections.Generic;
using Comfort.Common;
using DrakiaXYZ.BigBrain.Brains;
using EFT;
using EFT.Interactive;
using EFT.InventoryLogic;
using UnityEngine;
using UnityEngine.AI;

namespace Mercy
{
    // Allies (Joel 2026-12-10, docs/plans/1.2.0-allies.md; shipped inside 1.1.0 by his call).
    // Take point (Joel 2026-12-11): his own AI leads on with its raid (ORBIT/COMET/SAIN objectives),
    // not waiting for you; Follow me / Regroup brings him back.
    //
    // A bot in a friendly truce with you (Truce.Friendly: you treated him with your meds and let him
    // go; his whole squad with him) is an ally: he goes back for his gun first, then follows you and
    // takes orders from the ally menu (OrderMenu, ally mode). Who drives him:
    //   no fight   the Mercy_Ally layer (priority 26: above SAIN's combat layers 20-24 and ORBIT 19,
    //              below SAIN's avoid-threat 80 and our own Surrender 95 / Captor 70 / KeepAway 72)
    //              walks him per his order, loots, heals.
    //   a fight    the layer steps aside and SAIN fights as for any bot; then the layer takes him back.
    // Defends you: anyone hitting you, or any bot targeting you and pulling the trigger, becomes an
    // enemy of every ally within the defend radius (BotsGroup.AddEnemy; bots are registered as their
    // BotOwner).
    // Friendly fire: your hit on an ally is his to judge (ForgivesHit): a light hit in a fight he is in
    // is likely forgiven, a heavy one, a second one or one out of nowhere likely ends it for his squad.
    // Betrayal: decided once, privately, when he joins (Settings.AllyBetrayal x his personality's fight
    // lean x side). A man with that plan looks every few seconds for his moment (your back to him close
    // by, you in your inventory, you badly hurt) and may never find it. When he turns: no notice at all
    // (Joel); his truce with you ends quietly; his squad stays friendly unless they planned it too.
    internal enum AllyOrder { Follow, Hold, GoHere, Split, Point }

    internal sealed class AllyState
    {
        internal Player Bot, Friend;
        internal BotOwner Owner;
        internal string Name;
        internal int Squad, Slot;
        internal AllyOrder Order = AllyOrder.Follow;
        internal Vector3 Spot, Facing;
        internal float Since;
        internal int Hits;
        internal float LastHitAt = -100f;
        // Betrayal.
        internal bool Front;
        internal float NextBetray;
        // Rearm first.
        internal bool RearmDone;
        internal int RearmTries;
        internal List<Item> Skip;
        // Loot.
        internal float NextLootLook;
        internal int Looted;
        internal float FriendStillSince = -1f;
        internal Vector3 FriendLastPos;
        // Heal.
        internal float NextHealCheck;
        // Fight state, cached (IsActive runs per brain tick).
        internal bool InFight;
        internal float NextFightCheck;
        internal string Doing = "joining";
        // 2026-12-11 (Joel: "running in place"): your direction of travel, smoothed, from your
        // movement only (looking around never moves his spot); settle/sprint hysteresis; repath count.
        internal Vector3 Heading;
        internal bool Settled, Sprinting;
        internal int Repaths;
        internal float RepathWindow;
        // 2026-12-11 (Joel: "they move erratic"): you count as moving for a moment after you stop
        // (no settle on every stride); a step out of your way is finished, not re-decided per frame.
        internal float YouMovedAt = -100f;
        internal Vector3 RoomSpot;
        internal float RoomUntil;
        // Talk limit (AllyTalk).
        internal float SpokeAt = -100f;
        // Patch up (Joel 2026-12-11: as much as he can): treatments in a row until nothing is left.
        internal bool PatchUp, PatchBusy;
        internal int PatchToken, PatchDone;
        internal float PatchLimit;
        internal Item PatchItem;
        internal List<Item> PatchSkip;
    }

    internal static class Allies
    {
        private static readonly Dictionary<Player, AllyState> ByBot = new Dictionary<Player, AllyState>();
        internal static readonly List<AllyState> List = new List<AllyState>(8);
        private static readonly List<AllyState> Scratch = new List<AllyState>(8);
        private static readonly Dictionary<Player, HitAction> FriendHooks =
            new Dictionary<Player, HitAction>();
        private static readonly Dictionary<Player, float> AttackerNoted = new Dictionary<Player, float>();
        private static float _nextTick, _nextDefend;

        internal static bool Any => List.Count > 0;

        internal static bool TryGet(Player p, out AllyState a)
        {
            a = null;
            return p != null && ByBot.Count > 0 && ByBot.TryGetValue(p, out a);
        }

        internal static bool Is(Player p) => p != null && ByBot.Count > 0 && ByBot.ContainsKey(p);

        // ---- joining and leaving ------------------------------------------------------------

        internal static void Join(Player bot, Player friend, int squad, string why)
        {
            if (!Settings.AlliesEnabled.Value || !Perception.Alive(bot) || !Perception.Alive(friend) || friend.IsAI || !bot.IsAI) return;
            if (ByBot.ContainsKey(bot)) return;
            BotOwner o = bot.AIData?.BotOwner;
            if (o == null) return;
            var a = new AllyState
            {
                Bot = bot, Friend = friend, Owner = o, Squad = squad, Name = Restraint.Name(bot),
                Since = Time.time, Spot = bot.Position, Facing = bot.LookDirection,
                NextBetray = Time.time + 30f
            };
            // The front: his own make-up decides, once, privately.
            float chance = BetrayalChance(a, out string make);
            a.Front = chance > 0f && Dice.Value < chance;
            ByBot[bot] = a;
            List.Add(a);
            Escape.Forget(bot);   // no keep-away flight from you: he's with you now
            CaptorLoot.ForceWant(bot, false);
            HookFriend(friend);
            AssignSlots(squad);
            MercyPlugin.Log.LogInfo($"Ally: {a.Name} joins you ({why}); {Arsenal.DescribeArmed(bot)}; " +
                $"front {(a.Front ? "YES" : "no")} (chance {chance:0.000}: {make})");
        }

        // SurrenderRegistry hand-back: a squadmate still held when his squad turned friendly joins now.
        internal static void OnHandBack(Player p)
        {
            if (Truce.FriendOf(p, out Player friend, out int id) && !friend.IsAI) Join(p, friend, id, "his squad is friendly with you");
        }

        internal static void Leave(AllyState a, string why)
        {
            if (a == null || !ByBot.Remove(a.Bot)) return;
            List.Remove(a);
            try { a.Owner?.Sprint(false); } catch { }
            MercyPlugin.Log.LogInfo($"Ally: {a.Name} is no longer with you ({why})");
            if (List.Count == 0)
            {
                UnhookFriends();
                Trails.Clear();
                if (AllyTalk.Hushed > 0) MercyPlugin.Log.LogInfo($"Ally talk: {AllyTalk.Hushed} line(s) held back while you had allies");
                AllyTalk.Clear();
            }
            else AssignSlots(a.Squad);
        }

        private static float BetrayalChance(AllyState a, out string make)
        {
            float b = Settings.AllyBetrayal.Value;
            BotHistory h = SurrenderRegistry.HistoryOf(a.Bot);
            string pers = SurrenderRegistry.PersonalityOf(a.Bot, h) ?? "Normal";
            SainAdapter.Leanings(pers, out float fight, out _);
            float persMul = UMath.Pow(fight, 3f);   // Coward 0.6 -> 0.22, Chad 1.2 -> 1.7, Wreckless 1.5 -> 3.4
            EPlayerSide side = a.Bot.Profile?.Info?.Side ?? EPlayerSide.Savage;
            WildSpawnType role = a.Owner?.Profile?.Info?.Settings?.Role ?? WildSpawnType.assault;
            bool raider = role == WildSpawnType.pmcBot || role == WildSpawnType.exUsec;
            float sideMul = side != EPlayerSide.Savage || raider ? 2f : 0.6f;
            make = $"base {b:0.00} x personality {pers} {persMul:0.00} x {(side != EPlayerSide.Savage ? "PMC" : raider ? "Raider" : "Scav")} {sideMul:0.0}";
            return UMath.Clamp(b * persMul * sideMul, 0f, 0.9f);
        }

        // Follow order: slot 0 nearest you on your trail, then single file, squads together.
        private static void AssignSlots(int squad)
        {
            List.Sort((x, y) => x.Squad.CompareTo(y.Squad));
            for (int i = 0; i < List.Count; i++) List[i].Slot = i;
        }

        // ---- per frame (SurrenderRegistry.Tick) ----------------------------------------------

        internal static void Tick()
        {
            if (List.Count == 0) return;
            float now = Time.time;
            if (now < _nextTick) return;
            _nextTick = now + 0.25f;
            Scratch.Clear();
            for (int i = 0; i < List.Count; i++)
            {
                AllyState a = List[i];
                if (!Perception.Alive(a.Bot)) { Scratch.Add(a); continue; }
                if (!Perception.Alive(a.Friend)) { Scratch.Add(a); continue; }
                if (!Truce.IsFriendly(a.Bot, a.Friend)) { Scratch.Add(a); continue; }
                if (SurrenderRegistry.HoldsBot(a.Bot)) { Scratch.Add(a); continue; }
                try { Betrayal(a, now); } catch (System.Exception e) { MercyPlugin.Report("ally betrayal", e); }
                UpdateHeading(a);
                Vector3 fv = a.Friend.Velocity; fv.y = 0f;
                if (UMath.SqrMagnitude(fv) > 0.5f * 0.5f) a.YouMovedAt = now;
                if (now - a.RepathWindow >= 10f)
                {
                    if (a.Repaths > 12 && Settings.LogDecisions.Value)
                        MercyPlugin.Log.LogInfo($"Ally: {a.Name}: re-planned his route {a.Repaths} times in 10 s ({a.Doing}, order {a.Order})");
                    a.Repaths = 0; a.RepathWindow = now;
                }
            }
            for (int i = 0; i < Scratch.Count; i++)
            {
                AllyState a = Scratch[i];
                Leave(a, !Perception.Alive(a.Bot) ? "dead" : !Perception.Alive(a.Friend) ? "you're down" :
                         SurrenderRegistry.HoldsBot(a.Bot) ? "surrendered again" : "the truce is over");
            }
            Scratch.Clear();
            foreach (Player f in FriendHooks.Keys) RecordTrail(f);
            if (now >= _nextDefend)
            {
                _nextDefend = now + 0.5f;
                try { WatchShooters(now); } catch (System.Exception e) { MercyPlugin.Report("ally defend", e); }
            }
        }

        private static void UpdateHeading(AllyState a)
        {
            Vector3 v = a.Friend.Velocity; v.y = 0f;
            if (UMath.SqrMagnitude(a.Heading) < 0.01f)
            {
                Vector3 l = a.Friend.LookDirection; l.y = 0f;
                a.Heading = UMath.SqrMagnitude(l) > 0.01f ? UMath.Normalized(l) : UMath.Vector3Forward;
            }
            if (UMath.SqrMagnitude(v) > 0.8f * 0.8f) a.Heading = UMath.Normalized(Vector3.Slerp(a.Heading, UMath.Normalized(v), 0.35f));
        }

        // ---- your trail ------------------------------------------------------------------------
        // Where you actually walked, newest last, a point every 0.6 m, about 50 m of it. Followers
        // walk it: it goes round the corners you went round and never swings to your other side
        // when you turn about (the old spot "behind you along your heading" did, through you).
        private static readonly Dictionary<Player, List<Vector3>> Trails = new Dictionary<Player, List<Vector3>>();

        private static void RecordTrail(Player f)
        {
            if (!Perception.Alive(f)) return;
            if (!Trails.TryGetValue(f, out List<Vector3> t)) { t = new List<Vector3>(96); Trails[f] = t; }
            Vector3 p = f.Position;
            if (t.Count > 0)
            {
                Vector3 last = t[t.Count - 1];
                if (UMath.SqrMagnitude((UMath.Sub(p, last))) < 0.6f * 0.6f) return;
                if (UMath.SqrMagnitude((UMath.Sub(p, last))) > 15f * 15f) t.Clear();   // a jump (transit, teleport): start over
            }
            t.Add(p);
            if (t.Count > 90) t.RemoveRange(0, t.Count - 90);
        }

        // The point on your trail this far behind you, along the way you walked (false: no trail yet).
        internal static bool TrailPoint(Player f, float back, out Vector3 at)
        {
            at = f.Position;
            if (!Trails.TryGetValue(f, out List<Vector3> t) || t.Count == 0) return false;
            Vector3 prev = f.Position;
            float left = back;
            for (int i = t.Count - 1; i >= 0; i--)
            {
                float d = UMath.Distance(prev, t[i]);
                if (d >= left && d > 0.001f) { at = UMath.Lerp(prev, t[i], left / d); return true; }
                left -= d;
                prev = t[i];
            }
            at = t[0];
            return true;
        }

        // ---- the fight check (the layer steps aside) -----------------------------------------

        internal static bool InFight(AllyState a)
        {
            float now = Time.time;
            if (now < a.NextFightCheck) return a.InFight;
            a.NextFightCheck = now + 0.25f;
            bool fight = false;
            try
            {
                BotOwner o = a.Owner;
                BotHistory h = SurrenderRegistry.HistoryOf(a.Bot);
                if (now - h.FireAt < 6f || (o.Memory != null && o.Memory.IsUnderFire)) fight = true;
                EnemyInfo g = o.Memory?.GoalEnemy;
                if (!fight && g != null && !Perception.Same(g.Person, a.Friend) && !IsAllyPerson(g.Person) && Perception.Alive(Perception.PlayerOf(g.Person)))
                    fight = g.IsVisible || (g.HaveSeenPersonal && now - g.PersonalLastSeenTime < 12f);
            }
            catch { }
            if (fight != a.InFight)
            {
                a.InFight = fight;
                if (Settings.LogDecisions.Value) MercyPlugin.Log.LogInfo($"Ally: {a.Name}: {(fight ? "in a fight: his own AI (SAIN) fights it" : "fight over: back to your orders")}");
            }
            return fight;
        }

        private static bool IsAllyPerson(IPlayer p)
        {
            Player pl = Perception.PlayerOf(p);
            return pl != null && Is(pl);
        }

        // AllyLayer.IsActive.
        internal static bool WantsControl(Player p)
        {
            if (!TryGet(p, out AllyState a)) return false;
            if (InFight(a)) return false;
            // Joel 2026-12-11: Take point = his own AI (ORBIT/COMET/SAIN) carries on with his raid as it
            // was going to, and nobody waits for you (you can be left behind). Split up likewise. His gun
            // still comes first.
            // Joel 2026-12-11 (after a raid): "when I tell the bot to take point it almost always walks
            // backwards". His own AI with no questing mod installed is the game's patrol, which walks
            // him off to its own points. Take point is ours now: he leads ahead of you (Lead).
            if (a.Order == AllyOrder.Split) return !a.RearmDone;
            return true;
        }

        // ---- defending you -------------------------------------------------------------------

        private static void HookFriend(Player f)
        {
            if (f == null || FriendHooks.ContainsKey(f)) return;
            HitAction h = GameHook.Hit((info, part, absorbed) =>
            {
                Player shooter = null;
                try { shooter = Perception.PlayerOf(info.Player?.iPlayer); } catch { }
                if (shooter != null && shooter != f && !Is(shooter)) MercyPlugin.Try("ally defend", () => Attacked(f, shooter, "hit you"));
            });
            try { f.add_BeingHitAction(h); FriendHooks[f] = h; } catch { }
        }

        private static void UnhookFriends()
        {
            foreach (var kv in FriendHooks) { try { kv.Key.remove_BeingHitAction(kv.Value); } catch { } }
            FriendHooks.Clear();
        }

        // Bots targeting one of your allies' friends and pulling the trigger at him.
        private static void WatchShooters(float now)
        {
            GameWorld world = Singleton<GameWorld>.Instance;
            var all = world?.AllAlivePlayersList;
            if (all == null) return;
            foreach (Player f in FriendHooks.Keys)
            {
                if (!Perception.Alive(f)) continue;
                float r = Settings.AllyDefendRadius.Value + 60f;
                for (int i = 0; i < all.Count; i++)
                {
                    Player b = all[i];
                    if (b == null || b == f || !b.IsAI || Is(b) || !Perception.Alive(b)) continue;
                    if (UMath.SqrMagnitude((UMath.Sub(b.Position, f.Position))) > r * r) continue;
                    BotOwner o = b.AIData?.BotOwner;
                    EnemyInfo g = o?.Memory?.GoalEnemy;
                    if (g == null || !Perception.Same(g.Person, f)) continue;
                    ShootData sd = o.ShootData;
                    if (sd == null || !(sd.Shooting || now - sd.LastTriggerPressd < 1.5f)) continue;
                    Attacked(f, b, "shoots at you");
                }
            }
        }

        private static void Attacked(Player f, Player attacker, string how)
        {
            if (!Perception.Alive(attacker)) return;
            float now = Time.time;
            bool fresh = !AttackerNoted.TryGetValue(attacker, out float at) || now - at > 10f;
            AttackerNoted[attacker] = now;
            IPlayer person = attacker.IsAI ? (IPlayer)attacker.AIData?.BotOwner : attacker;
            if (person == null) return;
            float radius = Settings.AllyDefendRadius.Value;
            int n = 0;
            for (int i = 0; i < List.Count; i++)
            {
                AllyState a = List[i];
                if (a.Friend != f || !Perception.Alive(a.Bot)) continue;
                float dYou = UMath.Distance(a.Bot.Position, f.Position), dHim = UMath.Distance(a.Bot.Position, attacker.Position);
                // His own perception: gunfire at you is heard within the radius; beyond it, only if he sees the man.
                if (dYou > radius && !Perception.Sees(a.Bot, attacker, dHim)) continue;
                try { a.Owner.BotsGroup?.BotGroupHostility?.UpdatePlayerHostilityCollection(person, new HostilityEvaluationResult(BotHostilityStatus.Enemy, "Mercy: attacks an ally's friend")); n++; } catch { }
            }
            if (fresh && n > 0) MercyPlugin.Log.LogInfo($"Ally: {Restraint.Name(attacker)} {how}: {n} ally(ies) fight him");
        }

        // ---- friendly fire (Truce.Attacked) -------------------------------------------------

        internal static bool ForgivesHit(Player victim, Player shooter, float damage)
        {
            if (!TryGet(victim, out AllyState a) || a.Friend != shooter) return false;
            float now = Time.time;
            bool fight = InFight(a);
            bool again = now - a.LastHitAt < 120f;
            a.Hits++;
            a.LastHitAt = now;
            BotHistory h = SurrenderRegistry.HistoryOf(victim);
            string pers = SurrenderRegistry.PersonalityOf(victim, h) ?? "Normal";
            SainAdapter.Leanings(pers, out float lean, out _);
            // 2026-12-11 (Joel: "hits have always resulted in hostile"): the raid had 0-3 damage grazes
            // ending it at 0.25. A graze is now very likely let go; a real wound out of nowhere still isn't.
            float chance = (fight ? 0.9f : 0.6f) * (damage < 10f ? 1.4f : damage < 25f ? 1f : damage < 50f ? 0.5f : 0.2f) * (again ? 0.35f : 1f) / UMath.Max(0.5f, lean);
            chance = UMath.Clamp(chance, 0f, 0.95f);
            bool forgive = Dice.Value < chance;
            MercyPlugin.Log.LogInfo($"Ally: {a.Name} hit by you ({damage:0} damage, {(fight ? "in a fight" : "no fight on")}, hit {a.Hits}{(again ? ", again" : "")}, {pers}): " +
                $"forgive chance {chance:0.00}, roll -> {(forgive ? "lets it go" : "that's it")}");
            return forgive;
        }

        // ---- betrayal ------------------------------------------------------------------------

        private static void Betrayal(AllyState a, float now)
        {
            if (!a.Front || now < a.NextBetray) return;
            a.NextBetray = now + 3f;
            Player f = a.Friend, me = a.Bot;
            if (InFight(a)) return;
            if (!(Arsenal.GunInHands(me) || Arsenal.UsableGun(me) != null)) return;
            float d = UMath.Distance(me.Position, f.Position);
            if (d > 20f || !Perception.Sees(me, f, d)) return;
            Vector3 toMe = UMath.Sub(me.Position, f.Position); toMe.y = 0f;
            Vector3 look = f.LookDirection; look.y = 0f;
            string moment = null;
            if (!f.IsAI && f.HandsController != null && f.HandsController.IsInventoryOpen()) moment = "you're in your inventory";
            else if (UMath.SqrMagnitude(look) > 0.01f && Vector3.Angle(look, toMe) > 110f) moment = "your back is to him";
            else if (Arsenal.HealthFraction(f) < 0.45f) moment = "you're badly hurt";
            if (moment == null) return;
            // Nobody of his own squad watching would stop him; another ally of yours who sees him might.
            for (int i = 0; i < List.Count; i++)
            {
                AllyState o = List[i];
                if (o == a || o.Front || o.Squad == a.Squad) continue;
                if (UMath.Distance(o.Bot.Position, me.Position) < 25f && Perception.Sees(o.Bot, me, 25f)) return;
            }
            BotHistory h = SurrenderRegistry.HistoryOf(me);
            SainAdapter.Leanings(SurrenderRegistry.PersonalityOf(me, h) ?? "Normal", out float fight, out _);
            float chance = UMath.Clamp01(0.12f * fight);
            float roll = Dice.Value;
            if (roll >= chance) { if (Settings.VerboseLogs.Value) MercyPlugin.Log.LogInfo($"Ally: {a.Name}: a moment ({moment}), waits (roll {roll:0.00} of {chance:0.00})"); return; }
            Betray(a, moment);
        }

        internal static void Betray(AllyState a, string moment)
        {
            Player f = a.Friend;
            MercyPlugin.Log.LogInfo($"Ally: {a.Name} TURNS ON {Restraint.Name(f)} ({moment}); it was a front");
            Leave(a, "turned on you");
            Truce.EndFor(a.Bot, f, "he turned on you");
            try
            {
                Truce.TurnOn(a.Bot, f);
                if (!Arsenal.GunInHands(a.Bot))
                {
                    EquipmentSlot? slot = Arsenal.UsableGun(a.Bot);
                    BotWeaponSelector sel = a.Owner.WeaponManager?.Selector;
                    if (slot != null && sel != null) { sel.UpdateWeaponsList(); sel.TryChangeToSlot(slot.Value, true, r => { }); }
                }
            }
            catch (System.Exception e) { MercyPlugin.Report("betrayal", e); }
        }

        // Debug: the ally under your crosshair turns now.
        internal static void DebugBetray(Player me)
        {
            AllyState a = LookedAt(me, 60f);
            if (a == null) { OrderMenu.Notify("No ally under your crosshair", NoteKind.Error); return; }
            Betray(a, "debug key");
        }

        // ---- the menu's side -----------------------------------------------------------------

        // The ally under your crosshair, close and in sight.
        internal static AllyState LookedAt(Player me, float range)
        {
            if (List.Count == 0 || me == null) return null;
            Vector3 eye = Perception.Eye(me);
            AllyState best = null;
            float bestAngle = 12f;
            for (int i = 0; i < List.Count; i++)
            {
                AllyState a = List[i];
                if (a.Friend != me || !Perception.Alive(a.Bot)) continue;
                Vector3 to = UMath.Sub(Perception.Chest(a.Bot), eye);
                if (UMath.Magnitude(to) > range) continue;
                float ang = Vector3.Angle(me.LookDirection, to);
                if (ang >= bestAngle || !Perception.LineClear(eye, Perception.Chest(a.Bot))) continue;
                bestAngle = ang; best = a;
            }
            return best;
        }

        // Hears you: within shout range, half that with no clear line.
        internal static bool Hears(AllyState a, Player me)
        {
            if (a == null || me == null || a.Friend != me || !Perception.Alive(a.Bot)) return false;
            float d = UMath.Distance(a.Bot.Position, me.Position);
            float r = Settings.AllyShoutRange.Value;
            if (d <= r * 0.5f) return true;
            return d <= r && Perception.LineClear(Perception.Eye(me), Perception.Eye(a.Bot));
        }

        internal static int InEarshot(Player me)
        {
            int n = 0;
            for (int i = 0; i < List.Count; i++) if (Hears(List[i], me)) n++;
            return n;
        }

        // Who an order goes to: the looked-at man's squad (those who hear you), or everyone in earshot.
        internal static void Group(Player me, AllyState anchor, List<AllyState> into)
        {
            into.Clear();
            for (int i = 0; i < List.Count; i++)
            {
                AllyState a = List[i];
                if (a == anchor || (Hears(a, me) && (anchor == null || a.Squad == anchor.Squad))) into.Add(a);
            }
        }

        internal static void Give(List<AllyState> group, OrderKind k, Player me, Vector3 spot)
        {
            if (group == null || group.Count == 0) return;
            string who = group.Count == 1 ? group[0].Name : $"{group.Count} allies";
            int done = 0;
            switch (k)
            {
                case OrderKind.AllyRegroup:
                    // Every ally of yours within 150 m, heard or not (a regroup call carries).
                    for (int i = 0; i < List.Count; i++)
                    {
                        AllyState a = List[i];
                        if (a.Friend != me || UMath.Distance(a.Bot.Position, me.Position) > 150f) continue;
                        a.Order = AllyOrder.Follow; done++;
                    }
                    OrderMenu.Notify(done > 0 ? $"Regroup: {done} coming to you" : "Nobody close enough to regroup", done > 0 ? NoteKind.Success : NoteKind.Error);
                    MercyPlugin.Log.LogInfo($"Ally order Regroup: {done} ally(ies) within 150 m come back to you");
                    return;
                case OrderKind.AllyPatch:
                    foreach (AllyState a in group)
                    {
                        a.PatchUp = true; a.PatchBusy = false; a.PatchDone = 0; a.PatchToken++;
                        a.PatchSkip?.Clear();
                    }
                    break;
                default:
                    foreach (AllyState a in group)
                    {
                        a.Order = k == OrderKind.AllyFollow ? AllyOrder.Follow : k == OrderKind.AllyHold ? AllyOrder.Hold :
                                  k == OrderKind.AllyGoHere ? AllyOrder.GoHere : k == OrderKind.AllySplit ? AllyOrder.Split : AllyOrder.Point;
                        if (a.Order == AllyOrder.Hold) { a.Spot = a.Bot.Position; a.Facing = me.LookDirection; }
                        if (a.Order == AllyOrder.GoHere) { a.Spot = SpreadAround(spot, a.Slot); a.Facing = UMath.Sub(spot, me.Position); }
                    }
                    break;
            }
            OrderMenu.Notify($"{OrderMenu.Label(k)}: {who}", NoteKind.Success);
            MercyPlugin.Log.LogInfo($"Ally order {OrderMenu.Label(k)} to {who}{(k == OrderKind.AllyGoHere ? $" ({Perception.Flat(me.Position, spot):0} m from you)" : "")}");
        }

        private static Vector3 SpreadAround(Vector3 c, int slot)
        {
            if (slot == 0) return c;
            float ang = slot * 2.4f;   // golden-angle-ish spread
            Vector3 p = UMath.Add(c, UMath.Mul(new Vector3(UMath.Cos(ang), 0f, UMath.Sin(ang)), (1.4f + 0.5f * slot)));
            return NavMesh.SamplePosition(p, out NavMeshHit h, 2f, NavMesh.AllAreas) ? h.position : c;
        }

        // ---- lifetime ------------------------------------------------------------------------

        internal static void Clear()
        {
            UnhookFriends();
            ByBot.Clear();
            List.Clear();
            Scratch.Clear();
            AttackerNoted.Clear();
            Trails.Clear();
            AllyTalk.Clear();
        }

        internal static void RegisterLayers(List<string> brains, int priority) =>
            BrainManager.AddCustomLayer(typeof(AllyLayer), brains, priority);
    }

    internal sealed class AllyLayer : CustomLayer
    {
        public AllyLayer(BotOwner botOwner, int priority) : base(botOwner, priority) { }
        public override string GetName() => "Mercy_Ally";
        public override bool IsActive()
        {
            if (!Allies.Any) return false;
            long t0 = Perf.Begin();
            bool on = Allies.WantsControl(BotOwner?.GetPlayer);
            Perf.End(Perf.Sec.LayerCheck, t0);
            return on;
        }
        public override Action GetNextAction() => new Action(typeof(AllyLogic), "Ally");
        public override bool IsCurrentActionEnding() => !IsActive();
    }

    // What an ally does with no fight on: rearm, heal, loot, then his order.
    internal sealed class AllyLogic : CustomLogic
    {
        private bool _moving;
        private Vector3 _dest = new Vector3(float.NaN, 0f, 0f);
        private float _nextPath, _progressAt;
        private Vector3 _progressFrom;
        // A walk to something to pick up (his gun, loot).
        private Item _getItem;
        private Vector3 _getAt;
        private bool _getIsGun, _pickAsked;
        private float _getSince, _pickAt;
        private int _token;

        public AllyLogic(BotOwner botOwner) : base(botOwner) { }

        private Player Me => BotOwner.GetPlayer;

        public override void Start()
        {
            _moving = false; _dest.x = float.NaN; _getItem = null; _pickAsked = false; _token++; _hasLead = false;
        }

        public override void Stop()
        {
            if (_moving) { try { BotOwner.StopMove(); } catch { } _moving = false; }
            try { BotOwner.Sprint(false); } catch { }
            base.Stop();
        }

        public override void Update(CustomLayer.ActionData data)
        {
            Player me = Me;
            if (me == null || !Allies.TryGet(me, out AllyState a)) return;
            try { Run(me, a); }
            catch (System.Exception e) { MercyPlugin.Report("ally", e); }
        }

        private void Doing(AllyState a, string what)
        {
            if (a.Doing == what) return;
            a.Doing = what;
            if (Settings.LogDecisions.Value) MercyPlugin.Log.LogInfo($"Ally: {a.Name}: {what}");
        }

        private void Run(Player me, AllyState a)
        {
            float now = Time.time;
            SainAdapter.ReleaseLayer(BotOwner, SurrenderRegistry.HistoryOf(me));
            Player f = a.Friend;

            // Meds in hands: let them finish.
            BotFirstAid aid = BotOwner.Medecine?.FirstAid;
            if (aid != null && aid.Using) { Halt(); return; }

            // A pick-up in progress.
            if (_getItem != null) { RunGet(me, a, now); return; }

            // 1. His gun first.
            if (!a.RearmDone) { if (Rearm(me, a, now)) return; }

            // 2. Patch up (your order): one treatment after another until nothing is left he can treat.
            if (a.PatchUp) { PatchUp(me, a, now); return; }

            // 2b. On his own, when he isn't on the move: the game's own first aid (its thresholds).
            if (aid != null && now >= a.NextHealCheck)
            {
                a.NextHealCheck = now + 2f;
                bool stopped = a.Order != AllyOrder.Follow || UMath.Distance(me.Position, f.Position) < Settings.AllyFollowDistance.Value + 3f;
                if (stopped)
                {
                    bool can = false;
                    try { can = aid.ShallStartUse(); } catch { }
                    if (can)
                    {
                        Halt();
                        Doing(a, "patches himself up");
                        try { aid.TryApplyToCurrentPart(); } catch (System.Exception e) { MercyPlugin.Report("ally heal", e); }
                        return;
                    }
                }
            }

            // 3. Loot, when nothing presses.
            if (Settings.AllyLoot.Value && now >= a.NextLootLook && LootTime(a, me, f, now))
            {
                a.NextLootLook = now + 3f;
                if (FindLoot(me, a, out Item it, out Vector3 at, out string what))
                {
                    _getItem = it; _getAt = at; _getIsGun = false; _getSince = now; _pickAsked = false;
                    Doing(a, $"loots {what}");
                    return;
                }
            }

            // 4. His order.
            switch (a.Order)
            {
                case AllyOrder.Follow: Follow(me, a, f, now); break;
                case AllyOrder.Hold:
                case AllyOrder.GoHere: HoldAt(me, a, now); break;
                case AllyOrder.Point: Lead(me, a, f, now); break;
                case AllyOrder.Split: Halt(); break;   // armed now: the layer goes inactive next check
            }
        }

        // ---- patch up ----------------------------------------------------------------------------
        // Bleeds, fractures, wounds topped up to 95 %, destroyed limbs, worst first, with whatever he
        // carries (Medic.PickForAlly; the meds go in his hands as a prisoner's do: Player.SetInHands,
        // never BotFirstAid, whose thresholds stop well short of full). Then his gun back in hands.
        private void PatchUp(Player me, AllyState a, float now)
        {
            Halt();
            if (a.PatchBusy)
            {
                if (now < a.PatchLimit) return;
                a.PatchBusy = false; a.PatchToken++;
                SkipMeds(a, a.PatchItem);
                Doing(a, $"gave up on the {Medic.Name(a.PatchItem)} (took too long)");
            }
            bool found = Medic.PickForAlly(me, a.PatchSkip, out Meds item, out EBodyPart part, out string need, out bool anyNeed);
            if (a.PatchDone >= 15 || !found)
            {
                bool any = a.PatchDone > 0;
                string what = a.PatchDone >= 15 ? $"patched up ({a.PatchDone} treatments)" :
                              any ? (anyNeed ? $"patched up as far as his meds go ({a.PatchDone} treatment{(a.PatchDone > 1 ? "s" : "")})" : $"patched up ({a.PatchDone} treatment{(a.PatchDone > 1 ? "s" : "")})") :
                              anyNeed ? "has nothing that treats his wounds" : "has nothing to treat";
                OrderMenu.Notify($"{a.Name} {what}", any ? NoteKind.Success : NoteKind.Info);
                MercyPlugin.Log.LogInfo($"Ally: {a.Name}: {what}");
                a.PatchUp = false;
                a.PatchItem = null;
                Redraw(me);
                return;
            }
            int token = ++a.PatchToken;
            a.PatchBusy = true;
            a.PatchItem = item;
            a.PatchLimit = now + Medic.UseSeconds(item) + 12f;
            Doing(a, $"treats his {need} ({Medic.PartName(part)}) with his {Medic.Name(item)}");
            int variant = 0;
            try { variant = item.GetRandomAnimationVariant(); } catch { }
            MercyPlugin.Try("ally meds", () => me.SetInHands(item, part, variant, r => MercyPlugin.Try("ally meds ready", () =>
            {
                if (token != a.PatchToken) return;
                if (!r.Succeed || r.Value == null)
                {
                    a.PatchBusy = false;
                    SkipMeds(a, item);
                    MercyPlugin.Log.LogInfo($"Ally: {a.Name}: the game refused the {Medic.Name(item)} ({(r.Succeed ? "no meds controller" : r.Error)})");
                    return;
                }
                r.Value.SetOnUsedCallback(_ => MercyPlugin.Try("ally meds used", () =>
                {
                    if (token != a.PatchToken) return;
                    a.PatchBusy = false;
                    a.PatchDone++;
                    if (Settings.LogDecisions.Value) MercyPlugin.Log.LogInfo($"Ally: {a.Name}: treated his {need} ({part})");
                }));
            })));
        }

        private static void SkipMeds(AllyState a, Item it)
        {
            if (it != null) (a.PatchSkip ?? (a.PatchSkip = new List<Item>(2))).Add(it);
        }

        private void Redraw(Player me)
        {
            if (Arsenal.GunInHands(me)) return;
            EquipmentSlot? slot = Arsenal.UsableGun(me);
            BotWeaponSelector sel = BotOwner.WeaponManager?.Selector;
            if (slot != null && sel != null) MercyPlugin.Try("ally redraw", () => { sel.UpdateWeaponsList(); sel.TryChangeToSlot(slot.Value, true, r => { }); });
        }

        // ---- rearm -----------------------------------------------------------------------------

        private bool Rearm(Player me, AllyState a, float now)
        {
            if (Arsenal.GunInHands(me)) { a.RearmDone = true; Doing(a, "armed"); return false; }
            EquipmentSlot? slot = Arsenal.UsableGun(me);
            if (slot != null)
            {
                a.RearmDone = true;
                BotWeaponSelector sel = BotOwner.WeaponManager?.Selector;
                if (sel != null) MercyPlugin.Try("ally draw", () => { sel.UpdateWeaponsList(); sel.TryChangeToSlot(slot.Value, true, r => { }); });
                Doing(a, "draws his gun");
                return false;
            }
            if (a.RearmTries >= 3 || !Perception.TakeHeavy()) { if (a.RearmTries >= 3) { a.RearmDone = true; Doing(a, "no gun he can get: goes with you unarmed"); } return a.RearmTries < 3; }
            a.RearmTries++;
            Item gun = Arsenal.FindWeapon(me, me.Position, 0f, 45f, a.Skip, out Vector3 at);
            if (gun == null) { a.RearmDone = true; Doing(a, "no gun within 45 m: goes with you unarmed"); return false; }
            _getItem = gun; _getAt = at; _getIsGun = true; _getSince = now; _pickAsked = false;
            Doing(a, $"goes back for a {gun.ShortName.Localized()} {Perception.Flat(me.Position, at):0} m away");
            return true;
        }

        // Walk to the item, pick it up, (a gun) draw it.
        private void RunGet(Player me, AllyState a, float now)
        {
            if (now - _getSince > 30f) { GiveUp(a, "30 s and not there"); return; }
            if (_pickAsked) { if (now - _pickAt > 6f) GiveUp(a, "the pick-up didn't finish"); return; }
            if (Perception.Flat(me.Position, _getAt) < 1.3f)
            {
                Halt();
                if (!Arsenal.HandsEmpty(me) && !(me.HandsController is Player.FirearmController) && !Arsenal.IsMelee(me.HandsController?.Item)) return;
                _pickAsked = true; _pickAt = now;
                int token = ++_token;
                Item it = _getItem;
                if (_getIsGun)
                    MercyPlugin.Try("ally pick-up", () => Arsenal.PickUp(me, it, ok => MercyPlugin.Try("ally picked", () => Picked(me, a, it, ok, token))));
                else
                    MercyPlugin.Try("ally loot", () => TakeLoot(me, a, it, token));
                return;
            }
            MoveTo(me, a, _getAt, sprint: false, now);
        }

        private void Picked(Player me, AllyState a, Item it, bool ok, int token)
        {
            if (token != _token || !Perception.Alive(me)) return;
            _getItem = null;
            if (!ok || (_getIsGun && !Arsenal.Carries(me, it))) { (a.Skip ?? (a.Skip = new List<Item>(2))).Add(it); Doing(a, $"couldn't take the {it.ShortName.Localized()}"); return; }
            if (_getIsGun)
            {
                a.RearmDone = true;
                EquipmentSlot? slot = Arsenal.UsableGun(me) ?? Arsenal.GunOnBody(me);
                BotWeaponSelector sel = BotOwner.WeaponManager?.Selector;
                if (slot != null && sel != null) { sel.UpdateWeaponsList(); sel.TryChangeToSlot(slot.Value, true, r => { }); }
                Doing(a, $"picked up the {it.ShortName.Localized()}: armed");
            }
            else
            {
                a.Looted++;
                Doing(a, $"took the {it.ShortName.Localized()}");
            }
        }

        private void GiveUp(AllyState a, string why)
        {
            if (_getItem != null) (a.Skip ?? (a.Skip = new List<Item>(2))).Add(_getItem);
            if (_getIsGun && a.RearmTries >= 3) a.RearmDone = true;
            Doing(a, $"leaves the {_getItem?.ShortName?.Localized() ?? "item"} ({why})");
            _getItem = null; _pickAsked = false;
            Halt();
        }

        // ---- loot ------------------------------------------------------------------------------

        private static readonly Il2CppReferenceArray<Collider> Hits = new Il2CppReferenceArray<Collider>(256);
        private static readonly int LootMask = LayerMask.GetMask("Interactive", "Loot", "Deadbody");
        private static readonly HashSet<InteractableObject> Seen = new HashSet<InteractableObject>();

        // Looting only while nothing presses: holding or arrived, or you standing still a while near him.
        private static bool LootTime(AllyState a, Player me, Player f, float now)
        {
            if (a.Looted >= 12) return false;
            if (UMath.SqrMagnitude((UMath.Sub(f.Position, a.FriendLastPos))) > 1f) { a.FriendLastPos = f.Position; a.FriendStillSince = now; }
            switch (a.Order)
            {
                case AllyOrder.Hold:
                case AllyOrder.GoHere: return Perception.Flat(me.Position, a.Spot) < 3f;
                case AllyOrder.Follow: return a.FriendStillSince > 0f && now - a.FriendStillSince > 5f && UMath.Distance(me.Position, f.Position) < 15f;
                default: return false;
            }
        }

        private bool FindLoot(Player me, AllyState a, out Item best, out Vector3 bestAt, out string what)
        {
            best = null; bestAt = UMath.Vector3Zero; what = null;
            if (!Perception.TakeHeavy()) return false;
            bool needGun = Arsenal.UsableGun(me) == null && !Arsenal.GunInHands(me);
            Vector3 c = a.Order == AllyOrder.Follow ? me.Position : a.Spot;
            float floor = Settings.AllyLootValue.Value, bestScore = 0f;
            int n = Physics.OverlapSphereNonAlloc(c, 12f, Hits, LootMask, QueryTriggerInteraction.Ignore);
            Seen.Clear();
            try
            {
                for (int i = 0; i < n; i++)
                {
                    InteractableObject io = Arsenal.OwnerOfCollider(Hits[i]);
                    if (io == null || !Seen.Add(io)) continue;
                    Vector3 pos = io.transform.position;
                    if (UMath.SqrMagnitude((UMath.Sub(pos, a.Friend.Position))) < 2.5f * 2.5f) continue;   // what you are handling is yours
                    if (io is LootItem loot)
                        Consider(me, a, loot.Item, pos, needGun, floor, ref best, ref bestAt, ref bestScore);
                    else if (io is Corpse corpse && corpse.ItemOwner?.RootItem is CompoundItem root)
                    {
                        int k = 0;
                        foreach (Item it in root.GetAllItems())
                        {
                            if (++k > 300) break;
                            if (it == root || !(it.CurrentAddress is GridItemAddress) && !(it is Weapon)) continue;
                            Consider(me, a, it, pos, needGun, floor, ref best, ref bestAt, ref bestScore);
                        }
                    }
                }
            }
            finally { Seen.Clear(); Il2CppHelpers.Clear(Hits, n); }
            if (best == null) return false;
            what = $"a {best.ShortName.Localized()} {Perception.Flat(me.Position, bestAt):0} m away (worth {CaptorLoot.Value(best):0})";
            return true;
        }

        private static void Consider(Player me, AllyState a, Item it, Vector3 pos, bool needGun, float floor, ref Item best, ref Vector3 bestAt, ref float bestScore)
        {
            if (it == null || (a.Skip != null && a.Skip.Contains(it))) return;
            float score;
            if (it is Weapon) { if (!needGun) return; score = 1e9f; }
            else if (it is Meds) score = 5e8f;
            else { float v = CaptorLoot.Value(it); if (v < floor) return; score = v; }
            score /= 1f + Perception.Flat(me.Position, pos) * 0.1f;
            if (score <= bestScore) return;
            if (CaptorLoot.AddressFor(me, it, out _, out _) == null) return;
            best = it; bestAt = pos; bestScore = score;
        }

        private void TakeLoot(Player me, AllyState a, Item it, int token)
        {
            InventoryController ic = me.InventoryController;
            ItemAddress to = CaptorLoot.AddressFor(me, it, out _, out _);
            if (to == null) { Picked(me, a, it, false, token); return; }
            var move = ItemManipulator.Move(it, to, ic, true);
            if (move.Failed) { Picked(me, a, it, false, token); return; }
            ic.TryRunNetworkTransaction(move, r => MercyPlugin.Try("ally looted", () => Picked(me, a, it, r.Succeed, token)));
        }

        // ---- orders ----------------------------------------------------------------------------

        // 2026-12-11 rewrite (Joel: "they forget where they're going and move erratic"). The raid log
        // had every follower flipping follows you / with you / gives you room about once a second: he
        // caught up with his spot, settled and stopped, you walked 3.5 m on, he set off again (stop-go
        // on every stride); and his spot, "behind you along your heading", swung through you whenever
        // you turned about, so his path ran into you and he backed off, then tried again. Now:
        //   you moving   he walks your trail (Allies.TrailPoint), single file by slot, and never
        //                settles: close to his place he aims a little further up the trail and slows,
        //                so he keeps walking with you.
        //   you stopped  (for 0.8 s) he stops where he is if he's near you; only far off does he come in.
        //   too close    a step aside (across your way if you're walking), carried through, not
        //                re-decided every frame.
        private void Follow(Player me, AllyState a, Player f, float now)
        {
            Vector3 fwd = UMath.SqrMagnitude(a.Heading) > 0.01f ? a.Heading : UMath.Vector3Forward;
            float near = Settings.AllyFollowDistance.Value;
            float minGap = UMath.Max(2.5f, near * 0.6f);
            float back = near + 1.5f * a.Slot;
            bool youMoving = now - a.YouMovedAt < 0.8f;
            Vector3 want = TrailOr(f, back, fwd);
            float dYou = UMath.Distance(me.Position, f.Position);
            float dWant = Perception.Flat(me.Position, want);

            // A step out of your way, under way.
            if (now < a.RoomUntil)
            {
                if (Perception.Flat(me.Position, a.RoomSpot) > 0.7f && dYou < minGap + 1f) { MoveTo(me, a, a.RoomSpot, false, now, 0.8f); return; }
                a.RoomUntil = 0f;
            }
            if (dYou < 1.6f)
            {
                Vector3 off = UMath.Sub(me.Position, f.Position); off.y = 0f;
                if (youMoving)
                {
                    // Across your way, on the side he's already on.
                    Vector3 side = new Vector3(fwd.z, 0f, -fwd.x);
                    off = UMath.Dot(off, side) >= 0f ? side : UMath.Neg(side);
                }
                if (UMath.SqrMagnitude(off) < 0.01f) off = UMath.Neg(fwd);
                if (NavMesh.SamplePosition(UMath.Add(f.Position, UMath.Mul(UMath.Normalized(off), minGap)), out NavMeshHit sh, 1.5f, NavMesh.AllAreas))
                {
                    a.Settled = false;
                    a.RoomSpot = sh.position;
                    a.RoomUntil = now + 2.5f;
                    Doing(a, "gives you room");
                    MoveTo(me, a, sh.position, false, now, 0.8f);
                    return;
                }
            }

            float catchUp = Settings.AllyCatchUp.Value;
            if (a.Sprinting) { if (dYou < catchUp - 3f) a.Sprinting = false; }
            else if (dYou > catchUp) a.Sprinting = true;

            if (!youMoving)
            {
                if (a.Settled) { if (dYou > near + 4f) a.Settled = false; }
                else if (dYou <= near + 1.5f || dWant < 1.2f) a.Settled = true;
                if (a.Settled)
                {
                    Halt();
                    a.Sprinting = false;
                    Doing(a, "with you");
                    BotOwner.SetPose(f.PoseLevel < 0.7f ? 0.5f : 1f);
                    BotOwner.Steering.LookToDirection(fwd);
                    return;
                }
                Doing(a, a.Sprinting ? "runs to catch up" : "comes to you");
                BotOwner.SetPose(1f);
                MoveTo(me, a, want, a.Sprinting, now);
                return;
            }

            a.Settled = false;
            // Close to his place: aim further up your trail and ease off, so he walks on with you.
            bool close = dWant < 2.5f;
            Vector3 dest = close ? TrailOr(f, UMath.Max(minGap, back - 3f), fwd) : want;
            Doing(a, a.Sprinting ? "runs to catch up" : "follows you");
            BotOwner.SetPose(f.PoseLevel < 0.7f && !a.Sprinting ? 0.6f : 1f);
            MoveTo(me, a, dest, a.Sprinting, now, 1.2f, close && !a.Sprinting ? 0.75f : 1f);
        }

        // Take point: he goes ahead of you the way you're heading (your movement; standing, where you
        // look), 15 m out (+3 m per slot, alternating sides), on a spot he can reach by a sensible
        // route (else nearer), walks there and watches ahead; the spot moves on as you do. A fight
        // is his own AI's, as for every order.
        private float _nextLead;
        private Vector3 _lead, _leadDir;
        private bool _hasLead;

        private void Lead(Player me, AllyState a, Player f, float now)
        {
            bool youMoving = now - a.YouMovedAt < 0.8f;
            Vector3 dir = a.Heading;
            if (!youMoving) { Vector3 l = f.LookDirection; l.y = 0f; if (UMath.SqrMagnitude(l) > 0.01f) dir = UMath.Normalized(l); }
            if (UMath.SqrMagnitude(dir) < 0.01f) dir = UMath.Vector3Forward;
            if (!_hasLead || now >= _nextLead)
            {
                _nextLead = now + 1f;
                if (PickLead(f, dir, a.Slot, out Vector3 p) && (!_hasLead || UMath.SqrMagnitude((UMath.Sub(p, _lead))) > 3f * 3f || Vector3.Angle(dir, _leadDir) > 30f))
                {
                    _lead = p; _leadDir = dir; _hasLead = true;
                }
            }
            if (!_hasLead) { Follow(me, a, f, now); return; }
            float d = Perception.Flat(me.Position, _lead);
            if (d < 1.5f)
            {
                Halt();
                Doing(a, "on point, watching ahead");
                BotOwner.SetPose(0.8f);
                BotOwner.Steering.LookToDirection(_leadDir);
                return;
            }
            bool far = d > 30f;
            Doing(a, far ? "hurries ahead to take point" : "takes point");
            BotOwner.SetPose(1f);
            MoveTo(me, a, _lead, far, now, 3f, far ? 1f : 0.8f);
        }

        private static bool PickLead(Player f, Vector3 dir, int slot, out Vector3 at)
        {
            at = UMath.Vector3Zero;
            Vector3 side = new Vector3(dir.z, 0f, -dir.x);
            float lateral = slot == 0 ? 0f : (slot % 2 == 1 ? 3f : -3f) * ((slot + 1) / 2);
            float[] tries = { 15f + 3f * slot, 10f + 2f * slot, 6f + slot };
            foreach (float dist in tries)
            {
                Vector3 c = UMath.Add(UMath.Add(f.Position, UMath.Mul(dir, dist)), UMath.Mul(side, lateral));
                if (!NavMesh.SamplePosition(c, out NavMeshHit h, 4f, NavMesh.AllAreas)) continue;
                if (!Perception.PathTo(f.Position, h.position, out Vector3[] corners, out _) || corners == null) continue;
                float len = 0f;
                for (int i = 1; i < corners.Length; i++) len += UMath.Distance(corners[i - 1], corners[i]);
                if (len > dist * 2f + 5f) continue;   // round a wall or another floor: not "ahead"
                at = h.position;
                return true;
            }
            return false;
        }

        private static Vector3 TrailOr(Player f, float back, Vector3 fwd)
        {
            Vector3 p = Allies.TrailPoint(f, back, out Vector3 t) ? t : UMath.Sub(f.Position, UMath.Mul(fwd, back));
            return NavMesh.SamplePosition(p, out NavMeshHit h, 1.5f, NavMesh.AllAreas) ? h.position : p;
        }

        private void HoldAt(Player me, AllyState a, float now)
        {
            if (Perception.Flat(me.Position, a.Spot) < 1.2f)
            {
                Halt();
                Doing(a, a.Order == AllyOrder.Hold ? "holds here" : "holds where you sent him");
                BotOwner.SetPose(0.6f);
                Vector3 look = a.Facing; look.y = 0f;
                if (UMath.SqrMagnitude(look) > 0.01f) BotOwner.Steering.LookToDirection(UMath.Normalized(look));
                return;
            }
            Doing(a, a.Order == AllyOrder.Hold ? "goes back to his spot" : "moves where you sent him");
            BotOwner.SetPose(1f);
            MoveTo(me, a, a.Spot, sprint: Perception.Flat(me.Position, a.Spot) > 25f, now);
        }

        // A new route only when there is none, the target really moved (> 2 m, at most once a second),
        // or he made no progress for 4 s; otherwise the mover keeps walking the one it has.
        private void MoveTo(Player me, AllyState a, Vector3 dest, bool sprint, float now, float repathBeyond = 2f, float speed = 1f)
        {
            bool first = !_moving || float.IsNaN(_dest.x);
            bool moved = !first && UMath.SqrMagnitude((UMath.Sub(dest, _dest))) > repathBeyond * repathBeyond;
            bool stuck = !first && now - _progressAt > 4f;
            if (first || stuck || (moved && now >= _nextPath))
            {
                _nextPath = now + 1f;
                if (!Perception.PathTo(me.Position, dest, out Vector3[] corners, out _)) { Halt(); return; }
                if (first || stuck) { Relink(me); _progressFrom = me.Position; _progressAt = now; }
                _moving = true;
                _dest = dest;
                a.Repaths++;
                BotOwner.MovementResume();
                BotOwner.Mover.GoToByWay(corners, 0.5f);
            }
            if (DoorBusy()) { _progressFrom = me.Position; _progressAt = now; BotOwner.Sprint(false); return; }
            if (UMath.SqrMagnitude((UMath.Sub(me.Position, _progressFrom))) > 1f) { _progressFrom = me.Position; _progressAt = now; }
            BotOwner.SetTargetMoveSpeed(speed);
            BotOwner.Steering.LookToMovingDirection();
            BotOwner.Sprint(sprint);
        }

        private void Halt()
        {
            if (_moving) { BotOwner.StopMove(); _moving = false; }
            _dest.x = float.NaN;
            BotOwner.Sprint(false);
        }

        private void Relink(Player me)
        {
            BotMover mover = BotOwner.Mover;
            if (mover == null) return;
            Vector3 here = me.Position;
            mover.PositionOnWayInner = here;
            mover._prevSuccessLinkedFrom = here;
            mover._prevLinkPos = here;
            mover._lastGoodCastPoint = here;
            mover._lastGoodCastPointTime = Time.time;
            mover._prevPosLinkedTime = 0f;
        }

        private bool DoorBusy()
        {
            BotDoorOpener d = BotOwner.DoorOpener;
            if (d == null) return false;
            DoorInteractionStatus st;
            try { st = d.UpdateDoorInteractionStatus(); }
            catch { return false; }
            return st == DoorInteractionStatus.OpeningDoor || d.Interacting || BotOwner.Mover.CurrentState == EBotMoverState.NearDoor;
        }
    }
}
