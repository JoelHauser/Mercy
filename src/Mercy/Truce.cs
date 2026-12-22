using System.Collections.Generic;
using EFT;
using UnityEngine;

namespace Mercy
{
    // 0.28.0: after an ignored surrender (Captors.TryIgnore), the man who gave up and the bot that
    // wasn't interested in him (and that bot's squadmates who held fire at him) leave each other be
    // for a while, both ways, armed or not. Without it the hand-back dropped every hold-fire decision
    // about a man who had calmly picked his own gun back up (Restraint.ForgetPrisoner), and both
    // combat AIs still had the other as a known enemy a few metres away: a stale target became an
    // instant firefight that neither had chosen.
    //
    // Scope: (holder, other) pairs, never global, never damage immunity, no relationship edit. Made
    // to hold by the same hooks as restraint (GoalEnemy setter, ShootData.Shoot, SetTriggerPressed,
    // SAIN's target choice); the EnemyInfo ignore flag is not touched (a restraint may own it).
    // Ends for a pair:
    //   - self-defence: either of the two is hit by the other (BeingHitAction on both), at once,
    //     both ways; the victim's AI answers with its own perception;
    //   - either dies, or is held again (surrenders, is taken prisoner);
    //   - the time runs out. Then a holder who doesn't see the other has a stale target on him
    //     cleared (nothing reactivates from old memory); one who does sees an enemy and is judged as
    //     anyone else from here (normal faction relationships).
    internal static class Truce
    {
        private sealed class Pair
        {
            internal Player Holder, Other;
            internal string Why;
            internal float Since, Until;
            internal int Friend;   // > 0: a friendly squad (Friendly): ends together, notified, survives being held
        }

        private static int _nextFriend;
        private static readonly HashSet<int> Ended = new HashSet<int>();
        private static readonly Dictionary<int, string> FriendNames = new Dictionary<int, string>();

        internal static bool Active;   // the patches read only this when no truce exists
        private static readonly List<Pair> Pairs = new List<Pair>(4);
        private static readonly Dictionary<Player, HitAction> Hooks =
            new Dictionary<Player, HitAction>();
        private static readonly List<Player> Gone = new List<Player>(4);
        private static float _nextTick, _logAt;
        internal static int Blocked;

        internal static int Count => Pairs.Count;

        internal static bool Blocks(Player holder, IPlayer other)
        {
            if (!Active || holder == null || other == null) return false;
            for (int i = 0; i < Pairs.Count; i++)
                if (Pairs[i].Holder == holder && Perception.Same(other, Pairs[i].Other)) return true;
            return false;
        }

        // By profile id (SAIN's Enemy objects carry the id).
        internal static bool BlocksId(Player holder, string profileId)
        {
            if (!Active || holder == null || profileId == null) return false;
            for (int i = 0; i < Pairs.Count; i++)
                if (Pairs[i].Holder == holder && Pairs[i].Other != null && Pairs[i].Other.ProfileId == profileId) return true;
            return false;
        }

        internal static bool Holds(Player holder)
        {
            if (!Active || holder == null) return false;
            for (int i = 0; i < Pairs.Count; i++) if (Pairs[i].Holder == holder) return true;
            return false;
        }

        // The trigger guard's aim test (the restraint one: his body on the actual line of fire).
        internal static bool AimedAtPartner(Player shooter, out Player other)
        {
            other = null;
            for (int i = 0; i < Pairs.Count; i++)
            {
                Pair p = Pairs[i];
                if (p.Holder != shooter || !Perception.InLineOfFire(shooter, p.Other, 150f)) continue;
                other = p.Other;
                return true;
            }
            return false;
        }

        // The hand-back of a man whose surrender this bot ignored (SurrenderRegistry.Tick).
        internal static void Begin(SurrenderState s)
        {
            float secs = Settings.IgnoreTruceSeconds.Value;
            Player man = s?.Bot, ignorer = s?.IgnoredBy;
            if (secs <= 0f || !Perception.Alive(man) || !Perception.Alive(ignorer)) return;
            float now = Time.time;
            var names = new System.Text.StringBuilder(Restraint.Name(ignorer));
            Add(ignorer, man, now, secs, "ignored his surrender");
            Add(man, ignorer, now, secs, "was ignored by him");
            // His squadmates who went along with it (they held fire at the man).
            BotsGroup g = ignorer.AIData?.BotOwner?.BotsGroup;
            if (g != null)
            {
                for (int i = 0; i < g.MembersCount; i++)
                {
                    BotOwner m = g.BotAt(i);
                    Player mp = m?.GetPlayer;
                    if (mp == null || mp == ignorer || m.IsDead || !Perception.Alive(mp)) continue;
                    if (!Restraint.TryGet(man, mp, out RestraintEntry e) || !e.Holds || e.Final) continue;
                    Add(mp, man, now, secs, $"{Restraint.Name(ignorer)} ignored his surrender");
                    Add(man, mp, now, secs, $"{Restraint.Name(ignorer)}'s squad ignored him");
                    names.Append(", ").Append(Restraint.Name(mp));
                }
            }
            Active = Pairs.Count > 0;
            Hook(man);
            Hook(ignorer);
            if (Settings.LogRestraint.Value || Settings.LogEncounter.Value)
                MercyPlugin.Log.LogInfo($"Truce: {s.Name} ({Arsenal.DescribeArmed(man)}) and {names} leave each other be for up to {secs:0} s after the ignored surrender (ends at once if either hits the other)");
        }

        // 1.1.0: one man and one other, both ways (a prisoner you treated and let go, and you).
        internal static void Between(Player man, Player other, float secs, string why)
        {
            if (secs <= 0f || !Perception.Alive(man) || !Perception.Alive(other)) return;
            float now = Time.time;
            Add(man, other, now, secs, why);
            Add(other, man, now, secs, why);
            Active = Pairs.Count > 0;
            Hook(man);
            Hook(other);
            if (Settings.LogRestraint.Value || Settings.LogEncounter.Value || Settings.LogDecisions.Value)
                MercyPlugin.Log.LogInfo($"Truce: {Restraint.Name(man)} and {Restraint.Name(other)} leave each other be for up to {secs:0} s ({why}; ends at once if either hits the other)");
        }

        // Joel 2026-12-10: let go a man you treated and he is friendly to you, and so is his whole
        // squad (BotsGroup at that moment, prisoners included), for the rest of the raid (or secs
        // with the setting off). Shooting any of them, or any of them shooting you, ends it for all.
        internal static void Friendly(Player man, Player you, float secs, string why)
        {
            if (!Perception.Alive(man) || !Perception.Alive(you)) return;
            if (secs <= 0f) secs = 1e9f;
            float now = Time.time;
            int id = ++_nextFriend;
            var squad = new List<Player>(4) { man };
            try
            {
                BotsGroup g = man.AIData?.BotOwner?.BotsGroup;
                if (g != null)
                    for (int i = 0; i < g.MembersCount; i++)
                    {
                        BotOwner m = g.BotAt(i);
                        Player mp = m?.GetPlayer;
                        if (mp != null && !squad.Contains(mp) && !m.IsDead && Perception.Alive(mp)) squad.Add(mp);
                    }
            }
            catch (System.Exception e) { MercyPlugin.Report("friendly squad", e); }
            foreach (Player m in squad)
            {
                Add(m, you, now, secs, why, id);
                Add(you, m, now, secs, why, id);
                Hook(m);
            }
            Hook(you);
            Active = Pairs.Count > 0;
            // Allies: those not still held by you; a held one joins at his hand-back (Allies.OnHandBack).
            foreach (Player m in squad)
                if (!SurrenderRegistry.HoldsBot(m)) Allies.Join(m, you, id, why);
            string name = Nick(man);
            string label = squad.Count > 1 ? $"{name} and his squad" : name;
            FriendNames[id] = label;
            Show($"{label} {(squad.Count > 1 ? "are" : "is")} now friendly", false);
            MercyPlugin.Log.LogInfo($"Truce: FRIENDLY: {Restraint.Name(man)}{(squad.Count > 1 ? $" + {squad.Count - 1} squadmate(s)" : "")} and {Restraint.Name(you)} " +
                $"{(secs >= 1e8f ? "for the rest of the raid" : $"for {secs:0} s")} ({why}; ends for all of them if either side hits the other)");
        }

        // The man (or none) this bot is friendly with, and the friendly group's id.
        internal static bool FriendOf(Player bot, out Player friend, out int id)
        {
            friend = null; id = 0;
            if (!Active || bot == null) return false;
            for (int i = 0; i < Pairs.Count; i++)
                if (Pairs[i].Holder == bot && Pairs[i].Friend > 0 && Perception.Alive(Pairs[i].Other))
                { friend = Pairs[i].Other; id = Pairs[i].Friend; return true; }
            return false;
        }

        internal static bool IsFriendly(Player bot, Player friend)
        {
            if (!Active || bot == null || friend == null) return false;
            for (int i = 0; i < Pairs.Count; i++)
                if (Pairs[i].Holder == bot && Pairs[i].Other == friend && Pairs[i].Friend > 0) return true;
            return false;
        }

        // A betrayal: his pairs with that man end, quietly (Joel: no notice at all); his squad's stay.
        internal static void EndFor(Player bot, Player other, string why)
        {
            for (int i = Pairs.Count - 1; i >= 0; i--)
                if ((Pairs[i].Holder == bot && Pairs[i].Other == other) || (Pairs[i].Holder == other && Pairs[i].Other == bot)) Pairs.RemoveAt(i);
            Prune();
            MercyPlugin.Log.LogInfo($"Truce: {Restraint.Name(bot)} / {Restraint.Name(other)} ends quietly ({why})");
        }

        private static string Nick(Player p)
        {
            try { return p?.Profile?.Nickname ?? "He"; } catch { return "He"; }
        }

        // EFT's own notification, bottom right.
        private static void Show(string msg, bool warning)
        {
            try
            {
                if (warning) EFT.Communications.NotificationManager.DisplayWarningNotification(msg);
                else EFT.Communications.NotificationManager.DisplayMessageNotification(msg, EFT.Communications.ENotificationDurationType.Default, EFT.Communications.ENotificationIconType.Friend);
            }
            catch (System.Exception e) { MercyPlugin.Report("notification", e); }
        }

        // A friendly squad that has no pairs left: say so once.
        private static void Announce(string how)
        {
            foreach (int id in Ended)
            {
                bool left = false;
                for (int i = 0; i < Pairs.Count && !left; i++) left = Pairs[i].Friend == id;
                if (left || !FriendNames.TryGetValue(id, out string label)) continue;
                FriendNames.Remove(id);
                Show($"{label} {(label.EndsWith("squad") ? "are" : "is")} {how}", true);
            }
            Ended.Clear();
        }

        private static void Add(Player holder, Player other, float now, float secs, string why, int friend = 0)
        {
            for (int i = 0; i < Pairs.Count; i++)
                if (Pairs[i].Holder == holder && Pairs[i].Other == other)
                {
                    Pairs[i].Until = UMath.Max(Pairs[i].Until, now + secs);
                    if (friend > 0) Pairs[i].Friend = friend;
                    return;
                }
            if (Pairs.Count >= 64) return;
            Pairs.Add(new Pair { Holder = holder, Other = other, Why = why, Since = now, Until = now + secs, Friend = friend });
            Hook(holder);
            // His current target, if it is the other man, goes now (the chooser picks someone else).
            try
            {
                BotOwner o = holder.AIData?.BotOwner;
                EnemyInfo goal = o?.Memory?.GoalEnemy;
                if (goal != null && Perception.Same(goal.Person, other)) { o.ShootData?.EndShoot(); o.Memory.GoalEnemy = null; }
            }
            catch (System.Exception e) { MercyPlugin.Report("truce target", e); }
        }

        private static void Hook(Player p)
        {
            if ((object)p == null || Hooks.ContainsKey(p)) return;
            HitAction h = GameHook.Hit((info, part, absorbed) =>
            {
                Player shooter = null;
                try { shooter = Perception.PlayerOf(info.Player?.iPlayer); } catch { }
                if (shooter != null && shooter != p) Attacked(p, shooter, info.Damage);
            });
            try { p.add_BeingHitAction(h); Hooks[p] = h; } catch { }
        }

        private static void Unhook(Player p)
        {
            if ((object)p == null || !Hooks.TryGetValue(p, out var h)) return;
            try { p.remove_BeingHitAction(h); } catch { }
            Hooks.Remove(p);
        }

        // Joel 2026-12-11: kill one of a friendly squad and the rest turn on you at once, whatever any
        // hit judgement said (Player.OnPlayerDeadStatic, hooked by the plugin).
        internal static void OnDeath(Player dead, IPlayer killer, EFT.Ballistics.DamageInfo info, EBodyPart part)
        {
            try
            {
                if (!Active || dead == null) return;
                Player k = Perception.PlayerOf(killer);
                if (k == null || k == dead) return;
                int id = 0;
                for (int i = 0; i < Pairs.Count; i++)
                    if (Pairs[i].Holder == dead && Pairs[i].Other == k && Pairs[i].Friend > 0) { id = Pairs[i].Friend; break; }
                if (id == 0) return;
                var squad = new List<Player>(4);
                for (int i = Pairs.Count - 1; i >= 0; i--)
                {
                    if (Pairs[i].Friend != id) continue;
                    if (Pairs[i].Holder != k && Pairs[i].Holder != dead && !squad.Contains(Pairs[i].Holder)) squad.Add(Pairs[i].Holder);
                    Pairs.RemoveAt(i);
                }
                Ended.Add(id);
                Announce("hostile again");
                Prune();
                foreach (Player m in squad) TurnOn(m, k);
                MercyPlugin.Log.LogInfo($"Truce: ENDED: {Restraint.Name(k)} killed {Restraint.Name(dead)}; his squad ({squad.Count} left) turns on {Restraint.Name(k)} at once");
            }
            catch (System.Exception e) { MercyPlugin.Report("truce death", e); }
        }

        // Self-defence: a hit from his truce partner ends their truce both ways, now.
        private static void Attacked(Player victim, Player shooter, float damage)
        {
            if (!Active) return;
            // An ally hit by the man he's friendly with judges it himself (Allies.Forgive).
            if (Allies.ForgivesHit(victim, shooter, damage)) return;
            // An ally's stray round in you is no reason for his squad to turn (a betrayer has left the
            // allies before he fires, so his shots do end it).
            if (Allies.TryGet(shooter, out AllyState stray) && stray.Friend == victim)
            {
                MercyPlugin.Log.LogInfo($"Truce: {Restraint.Name(shooter)}'s stray round hit {Restraint.Name(victim)} ({damage:0} damage): an accident, the friendship holds");
                return;
            }
            bool ended = false;
            Turning.Clear();
            for (int i = Pairs.Count - 1; i >= 0; i--)
            {
                Pair p = Pairs[i];
                if ((p.Holder == victim && p.Other == shooter) || (p.Holder == shooter && p.Other == victim))
                {
                    if (p.Friend > 0) Ended.Add(p.Friend);
                    Turning.Add(p);
                    Pairs.RemoveAt(i);
                    ended = true;
                }
            }
            if (!ended) return;
            // A friendly squad ends together: hit one of them (or be hit by one) and all turn.
            if (Ended.Count > 0)
                for (int i = Pairs.Count - 1; i >= 0; i--)
                    if (Ended.Contains(Pairs[i].Friend)) { Turning.Add(Pairs[i]); Pairs.RemoveAt(i); }
            Announce("hostile again");
            Prune();
            // 2026-12-11 (Joel: "they don't shoot back once they turn hostile"): the raid log showed
            // the squad reading "no enemy targeted" for a minute after the hit. Their hit reaction
            // had run into the truce's own target block, and nothing re-armed it. Each of them now
            // takes the other side as an enemy at once.
            for (int i = 0; i < Turning.Count; i++) TurnOn(Turning[i].Holder, Turning[i].Other);
            Turning.Clear();
            MercyPlugin.Log.LogInfo($"Truce: ENDED: {Restraint.Name(shooter)} hit {Restraint.Name(victim)}; {Restraint.Name(victim)} may defend himself (his own AI)");
        }

        private static readonly List<Pair> Turning = new List<Pair>(8);

        // A bot whose truce with the other ended in violence: the other is his enemy now. The
        // scenario's observer override on the other goes, the game's ignore flag on him is cleared
        // (unless a restraint owns it), and his group adds him (the game's own path, as a hit would).
        internal static void TurnOn(Player bot, Player other)
        {
            if (bot == null || other == null || bot == other || !bot.IsAI || !Perception.Alive(bot) || !Perception.Alive(other)) return;
            try
            {
                BotOwner o = bot.AIData?.BotOwner;
                if (o == null) return;
                ScenarioShield.LiftFor(bot, other);
                IPlayer person = other.IsAI ? (IPlayer)other.AIData?.BotOwner : other;
                if (person == null) return;
                // 1.3.5: BotsGroup.AddEnemy is gone; the group's hostility collection is changed the way
                // the game does it after a rule says "enemy" (enemies/neutrals moved, events raised).
                o.BotsGroup?.BotGroupHostility?.UpdatePlayerHostilityCollection(person, new HostilityEvaluationResult(BotHostilityStatus.Enemy, "Mercy: truce broken"));
                EnemyInfo info = Perception.InfoAbout(o, other);
                if (info != null && info.IgnoreUntilAggression && !Restraint.HoldsFire(bot, person)) info.SetIgnoreState(false);
            }
            catch (System.Exception e) { MercyPlugin.Report("truce turn", e); }
        }

        // Every 0.5 s (Restraint.Tick): dead or re-held partners, and the time limit.
        internal static void Tick()
        {
            if (!Active || Time.time < _nextTick) return;
            float now = Time.time;
            _nextTick = now + 0.5f;
            for (int i = Pairs.Count - 1; i >= 0; i--)
            {
                Pair p = Pairs[i];
                if (!Perception.Alive(p.Holder) || !Perception.Alive(p.Other)) { Pairs.RemoveAt(i); continue; }
                // A friendly squadmate still held by you stays friendly (his surrender runs as usual).
                if (p.Friend == 0 && (SurrenderRegistry.HoldsBot(p.Holder) || SurrenderRegistry.HoldsBot(p.Other)))
                {
                    Pairs.RemoveAt(i);
                    if (Settings.LogRestraint.Value) MercyPlugin.Log.LogInfo($"Truce: {Restraint.Name(p.Holder)} / {Restraint.Name(p.Other)} ends: one of them is held again (that surrender's own decisions apply)");
                    continue;
                }
                if (now < p.Until) continue;
                if (p.Friend > 0) Ended.Add(p.Friend);
                Pairs.RemoveAt(i);
                BotOwner o = p.Holder.AIData?.BotOwner;
                EnemyInfo info = o != null ? Perception.InfoAbout(o, p.Other) : null;
                bool sees = info != null && info.IsVisible;
                bool cleared = false;
                if (!sees)
                    try { if (o?.Memory?.GoalEnemy != null && Perception.Same(o.Memory.GoalEnemy.Person, p.Other)) { o.Memory.GoalEnemy = null; cleared = true; } } catch { }
                if (Settings.LogRestraint.Value || Settings.LogEncounter.Value)
                    MercyPlugin.Log.LogInfo($"Truce: {Restraint.Name(p.Holder)}'s truce with {Restraint.Name(p.Other)} ends after {now - p.Since:0} s " +
                        $"({(sees ? $"he sees him, {UMath.Distance(p.Holder.Position, p.Other.Position):0} m: judged as anyone else from here" : "not in sight")}){(cleared ? "; a stale target on him cleared" : "")}");
            }
            if (Ended.Count > 0) Announce("no longer friendly");
            Prune();
        }

        // Hooks only on men still in a pair; Active follows the list.
        private static void Prune()
        {
            Active = Pairs.Count > 0;
            if (Hooks.Count == 0) return;
            Gone.Clear();
            foreach (Player p in Hooks.Keys)
            {
                bool used = false;
                for (int i = 0; i < Pairs.Count && !used; i++) used = Pairs[i].Holder == p || Pairs[i].Other == p;
                if (!used) Gone.Add(p);
            }
            for (int i = 0; i < Gone.Count; i++) Unhook(Gone[i]);
            Gone.Clear();
        }

        internal static void LogBlocked(Player shooter, Player other, string where)
        {
            Blocked++;
            if (Time.realtimeSinceStartup - _logAt < 2f) return;
            _logAt = Time.realtimeSinceStartup;
            MercyPlugin.Log.LogInfo($"Truce: {Restraint.Name(shooter)}'s fire at {Restraint.Name(other)} held back at {where} (ignored surrender, truce)");
        }

        // Raid end, disable, teardown.
        internal static void Clear()
        {
            Gone.Clear();
            foreach (Player p in Hooks.Keys) Gone.Add(p);
            for (int i = 0; i < Gone.Count; i++) Unhook(Gone[i]);
            Gone.Clear();
            Hooks.Clear();
            Pairs.Clear();
            Ended.Clear();
            FriendNames.Clear();
            Active = false;
            Blocked = 0;
        }
    }
}
