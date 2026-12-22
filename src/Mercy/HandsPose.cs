using EFT;
using EFT.InventoryLogic;
using UnityEngine;

namespace Mercy
{
    // 0.16.0: where his hands are is an order of its own (Hands on head / Hands up), apart from his
    // posture (standing, kneeling: Order + Kneel). Both a player's menu and a bot captor's plan reach
    // it through Orders.Give, the same validated path.
    //
    //   HandsOnHead  what he was told (cleared when he stops complying: SetPhase, ResetEncounter)
    //   HeadHands    0..1, eased here every frame; Kneel.ApplyHands poses the arms from it, standing
    //                or kneeling, on top of the hands-up arms (ArmPose.Apply), so a change either way
    //                is a blend, never a snap.
    //
    // Only empty hands move: with a drop still under way (a weapon in his hands, items being
    // dropped on order) the target stays 0 until the game reports his hands empty, so a weapon is
    // never hidden inside the pose. Arms coming down (an escape, a draw) bring the weight down with
    // them (it is multiplied by the arms' own weight).
    //
    // Kneeling keeps the timing every descent style was tuned with: while he goes down with his
    // hands going to his head, the style's own hand window leads; while he gets up without the
    // order to keep them there, they leave by that window. A compliant rise with the order kept
    // leaves them on his head (and he doesn't brace on his knee: Kneel.PickBrace).
    internal static class HandsPose
    {
        internal static string Set(SurrenderState s, bool on, string why)
        {
            string posture = Posture(s);
            if (s.HandsOnHead == on)
                return on ? $"{s.Name} already has his hands on his head" : $"{s.Name} already has his hands up";
            s.HandsOnHead = on;
            s.HeadHandsLogged = false;
            if (on) s.HeadHelmet = s.Bot?.Equipment?.GetSlot(EquipmentSlot.Headwear)?.ContainedItem != null;
            Gestures.Cancel(s, on ? "hands to his head" : "hands back up");
            bool waits = on && !HandsFree(s);
            if (Settings.LogDecisions.Value || Settings.LogKneel.Value)
                MercyPlugin.Log.LogInfo($"{s.Name}: hands {(on ? "on his head" : "up")} ({why}; {posture}, posture unchanged){(waits ? "; waits for his hands to be empty first" : "")}");
            return on ? $"{s.Name} puts his hands on his head ({posture})" : $"{s.Name} raises his hands ({posture})";
        }

        internal static string Posture(SurrenderState s)
        {
            switch (s.Kneel)
            {
                case KneelPhase.Down: return "on his knees";
                case KneelPhase.GoingDown: return "getting down";
                case KneelPhase.GettingUp: return "getting up";
            }
            return "standing";
        }

        // Empty hands, arms up, nothing being dropped: the hands may move.
        private static bool HandsFree(SurrenderState s) =>
            s.ArmsUp && s.Progress >= 0.999f && !s.DropPending && !s.HandsPending && !s.DrawPending &&
            s.DropQueue.Count == 0 && s.ReportAt <= 0f && Arsenal.HandsEmpty(s.Bot);

        // Joel 2026-12-10: running to catch up while following, his arms come down and swing
        // like any runner's; once he walks again (or stops following) they go back up. Not while
        // treating (Medic owns the arms then).
        private static void RunArms(SurrenderState s)
        {
            bool down = s.FollowCatchUp && s.Order == Order.Follow && s.Phase == Phase.HandsUp && !s.Treating;
            if (down && !s.RunArmsDown)
            {
                s.RunArmsDown = true;
                s.LowerArms(Settings.LowerSeconds.Value);
            }
            else if (!down && s.RunArmsDown)
            {
                s.RunArmsDown = false;
                if (s.Phase == Phase.HandsUp && !s.Treating) s.RaiseArms();
            }
        }

        // 1.1.1 (Joel, from the lying-down test): a man on the ground shows the game's own prone pose;
        // he gets up, then raises his hands. IsInPronePose flips the moment BotLay is told (the
        // animator then takes a second or more to lie down or stand up), so the game's movement state
        // says whether his body is down: ProneIdle / ProneMove, and the two transitions Transit2Prone
        // (going down) and Prone2Stand (getting up). Assembly-CSharp 0.16.9 EPlayerState.
        internal static bool Down(Player p)
        {
            if (p == null) return false;
            if (p.IsInPronePose) return true;
            if (EuphoriaAdapter.Down(p)) return true;   // 1.1.1 (Forge issue #2): its ragdoll has his body
            EPlayerState st;
            try { st = p.CurrentStateName; } catch { return false; }
            return st == EPlayerState.ProneIdle || st == EPlayerState.ProneMove || st == EPlayerState.Prone2Stand || st == EPlayerState.Transit2Prone;
        }

        internal const float ProneSettle = 0.35f;   // s on his feet before the hands go up
        internal const float ProneLower = 0.3f;     // s: hands down as he goes to the ground

        // Raising waits while he is down and for ProneSettle after; the hands come down if he goes
        // down with them up. One log line each way.
        internal static void TrackLyingDown(SurrenderState s)
        {
            bool down = Down(s.Bot);
            float now = Time.time;
            if (down)
            {
                if (!s.LyingDown)
                {
                    s.LyingDown = true;
                    Gestures.Cancel(s, "lying down");
                    MercyPlugin.Log.LogInfo($"{s.Name}: on the ground ({(EuphoriaAdapter.Down(s.Bot) ? "knocked down by Euphoria-Style Ragdolls" : s.Bot.CurrentStateName.ToString())}); his hands stay down until he is on his feet");
                }
                s.UpSince = -1f;
                return;
            }
            if (s.UpSince < 0f) s.UpSince = now;
            if (s.LyingDown && now - s.UpSince >= ProneSettle)
            {
                s.LyingDown = false;
                MercyPlugin.Log.LogInfo($"{s.Name}: on his feet ({now - s.UpSince:0.00} s settled); {(s.ArmsUp ? "raises his hands" : "hands stay down")}");
            }
        }

        // SurrenderRegistry.Tick, after Kneel.Update, every frame.
        internal static void Update(SurrenderState s, float dt)
        {
            if (s.Dead || s.Bot == null) return;
            RunArms(s);
            bool want = s.HandsOnHead && s.Phase == Phase.HandsUp && HandsFree(s);
            float secs = UMath.Max(0.05f, Settings.HandsOnHeadSeconds.Value);
            // 0.22.0: out of the hold-up (fire, an escape, a draw) the hands leave his head promptly.
            if (s.Phase != Phase.HandsUp) secs = UMath.Min(secs, 0.35f);
            float next = Profile(s, want ? 1f : 0f, secs, dt);
            KneelStyle st = s.KneelStyle;
            // About to kneel (turning to face, looking for room) or going down: the descent's own
            // window brings the hands up as he settles (if they weren't on his head already), the
            // timing each descent style was tuned with; they don't go up first while he stands.
            // (Eased here: the window is linear in the kneel's time; the weight is used as it is.)
            bool aboutToKneel = want && s.Kneel == KneelPhase.Standing && s.Order == Order.Kneel && s.KneelFallback == null && Settings.KneelEnabled.Value;
            if (aboutToKneel) next = s.HeadHands;
            else if (st != null && s.Kneel == KneelPhase.GoingDown && want)
                next = UMath.Max(s.HeadHands, UMath.SmoothStep(0f, 1f, UMath.InverseLerp(st.HandsA, st.HandsB, s.KneelT)));
            else if (st != null && s.Kneel == KneelPhase.GettingUp && !s.HandsOnHead)
                next = UMath.Min(next, UMath.SmoothStep(0f, 1f, UMath.InverseLerp(st.HandsA, st.HandsB, s.KneelT)));
            next = UMath.Clamp01(next);
            // Whatever moved it this frame, its speed is carried on (a window handing over to the
            // profile, or the profile reversing, continues at the speed the hands already have).
            s.HeadHandsVel = dt > 1e-4f ? (next - s.HeadHands) / dt : 0f;
            if (next <= 0f || next >= 1f) s.HeadHandsVel = 0f;
            s.HeadHands = next;
            if (s.HeadHands >= 1f && !s.HeadHandsLogged)
            {
                s.HeadHandsLogged = true;
                if (Settings.LogKneel.Value)
                    MercyPlugin.Log.LogInfo($"{s.Name}: hands on his head ({Posture(s)}{(s.HeadHelmet || s.KneelHelmet ? ", helmet" : "")})");
            }
        }

        // 0.22.0: up to the head or back down as one eased move whose speed never jumps. Before, a
        // constant rate eased by SmoothStep: an order reversed mid-move flipped the hands' speed from
        // +v to -v in one frame (and SmoothStep's slope made it worst halfway). Now an acceleration-
        // limited profile: from rest the move takes `secs` (accelerate half, brake half); reversed
        // halfway, the hands slow, stop and come back along the same path (Kneel.ApplyHands' curve).
        private static float Profile(SurrenderState s, float target, float secs, float dt)
        {
            float x = s.HeadHands, v = s.HeadHandsVel;
            float d = target - x;
            if (UMath.Abs(d) < 1e-4f && UMath.Abs(v) < 0.05f) { s.HeadHandsVel = 0f; return target; }
            float acc = 4f / (secs * secs), vmax = 2f / secs;
            float vWant = UMath.Sign(d) * UMath.Min(vmax, UMath.Sqrt(2f * acc * UMath.Abs(d)));
            v = UMath.MoveTowards(v, vWant, acc * dt);
            float nx = x + v * dt;
            if ((target - nx) * d <= 0f) { nx = target; v = 0f; }   // arrived (no overshoot)
            s.HeadHandsVel = v;
            return nx;
        }

        // The weight the arms are posed with (0 none .. 1 fully on his head). Already eased by its
        // profile (Update).
        internal static float Weight(SurrenderState s)
        {
            if (s == null || s.HeadHands <= 0f || Kneel.Off(KneelPoseIsolate.Hands)) return 0f;
            return s.HeadHands * s.Weight * Settings.HandsBehindHeadStrength.Value;
        }

        internal static bool Posing(SurrenderState s) => s != null && s.HeadHands > 0f && s.Weight > 0f;

        internal static bool Helmet(SurrenderState s) => Kneel.Active(s) ? s.KneelHelmet : s.HeadHelmet;
    }
}
