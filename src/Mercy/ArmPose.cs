using SPTushonka.Reflection.Patching;
using System.Reflection;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace Mercy
{
    // Player.VisualPass (run from Player.LateUpdate) is where the game finishes the arm
    // IK that keeps the hands on the weapon: FBBIKUpdate, IkProcess, AdjustElbows,
    // IkApply, then HandsController.ManualLateUpdate. A postfix there is the last word
    // on the arm bones before the frame renders.
    //
    // SPT 5.0 (EFT 1.3.5): the arms of nearby players are solved together, after every VisualPass:
    // VisualPass queues the player (EnqueueLocalSceneIkPlayer) and the batch then writes his arm bones
    // and calls Player.IkApply (order seen in game with Smoker's IK trace, 2026-12-09). So a man who
    // was queued this frame is posed after his IkApply, everyone else at the end of VisualPass, and
    // nobody twice in one frame (a second pass would blend partial weights twice).
    internal sealed class ArmPosePatch : MercyPatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(Player), nameof(Player.VisualPass));

        [PatchPostfix]
        // Runs for every player every frame, so the common case (nobody held) is one static
        // count test. The game only calls VisualPass for the living (Player.LateUpdate checks
        // HealthController.IsAlive), and a held bot that died is flagged Dead by the game's
        // death event: no bone is ever written after death, the ragdoll is the game's alone.
        private static void Postfix(Player __instance)
        {
            if (!SurrenderRegistry.Any) return;
            if (!SurrenderRegistry.TryGet(__instance, out SurrenderState s) || s.Dead) return;
            // Frames on which the body animator didn't run (Player.ComplexUpdate sets
            // _bodyupdated; a bot updated in the fixed-update queue skips frames at high fps):
            // the bones still hold last frame's finished pose, ours included. Posing again on top
            // of it blended partial weights twice (arms and hands crept towards their targets,
            // then jumped back on the next animated frame). Nothing else writes the arm bones on
            // those frames with empty hands (AbstractHandsController.ManualLateUpdate is empty).
            if (!Kneel.BodyUpdated(__instance)) { s.PosePending = false; return; }
            if (s.IkQueuedFrame == Time.frameCount)
            {
                // Still pending from the last time he was queued: his IkApply never came. After a few
                // in a row he is posed here instead (ArmBatchAppliedPatch takes it back if it runs).
                if (s.PosePending && ++s.IkMissed == 3)
                    MercyPlugin.Log.LogWarning($"{s.Name}: queued for the game's arm batch but never finished by it; posed at the end of VisualPass");
                s.PosePending = s.IkMissed < 3;
                if (s.PosePending) return;
            }
            else s.PosePending = false;
            NoteWhere(s, 1);
            Pose(__instance, s);
        }

        // Once per surrender and place, so a log shows which of the two poses him.
        internal static void NoteWhere(SurrenderState s, int where)
        {
            if ((s.PosedWhere & where) != 0) return;
            s.PosedWhere |= where;
            if (Settings.LogDecisions.Value || Settings.VerboseLogs.Value)
                MercyPlugin.Log.LogInfo($"{s.Name}: posed {(where == 1 ? "at the end of VisualPass" : "after the game's arm batch")}");
        }

        internal static void Pose(Player __instance, SurrenderState s)
        {
            // 1.1.1 (a player's video + Joel's test): lying down, the hands-up arms were laid over a
            // body on the ground. While he is down (HandsPose.Down: prone or the game's lie-down /
            // get-up transition) his hands come down quickly (SurrenderRegistry: LyingDown) and
            // nothing else of ours is posed: the game's prone pose shows until he is on his feet.
            bool down = s.LyingDown;
            if (down && s.Weight <= 0f) return;
            // The arms' hinge axes, from the game's own pose, before anything of ours touches it.
            if (!s.ArmAxisOk[0] || !s.ArmAxisOk[1]) ArmPose.MeasureAxes(__instance, s);
            bool kneel = !down && Kneel.Posing(s);
            bool look = !down && Presence.Posing(s);
            bool head = !down && HandsPose.Posing(s);   // 0.16.0: hands on head, standing or kneeling
            if (s.Weight <= 0f && !kneel && !look) return;
            long t0 = Perf.Begin();
            // One owner per bone, in order: the kneel's body (pelvis, torso, legs), the torso's
            // share of a look and a flinch's hunch (upper spine, collarbones), then the hands-up
            // arms in the corrected torso frame, the neck and head (look, flinch), then the
            // hands-behind-head arms (they follow the head), then the knee brace (one arm). The
            // standing pose never runs after the kneel's.
            if (kneel)
            {
                try { Kneel.ApplyBody(__instance, s); }
                catch (System.Exception e) { MercyPlugin.Report("kneel pose", e); }
            }
            if (look)
            {
                try { Presence.ApplyUpper(__instance, s); }
                catch (System.Exception e) { MercyPlugin.Report("look torso", e); }
            }
            if (s.Weight > 0f) ArmPose.Apply(__instance, s);
            if (look)
            {
                try { Presence.ApplyHead(__instance, s); }
                catch (System.Exception e) { MercyPlugin.Report("look head", e); }
            }
            if (kneel || head)
            {
                try { if (head) Kneel.ApplyHands(__instance, s); if (kneel) Kneel.ApplyBrace(__instance, s); }
                catch (System.Exception e) { MercyPlugin.Report("kneel hands", e); }
            }
            // 0.24.0: the fingers last, over whatever posed the hands this frame.
            if (s.Weight > 0f)
            {
                try { Fingers.Apply(__instance, s); }
                catch (System.Exception e) { MercyPlugin.Report("fingers", e); }
            }
            Perf.End(Perf.Sec.Pose, t0);
        }
    }

    internal sealed class ArmBatchQueuedPatch : MercyPatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(Player), nameof(Player.EnqueueLocalSceneIkPlayer));

        [PatchPostfix]
        private static void Postfix(Player player)
        {
            if (!SurrenderRegistry.Any || player == null) return;
            if (SurrenderRegistry.TryGet(player, out SurrenderState s)) s.IkQueuedFrame = Time.frameCount;
        }
    }

    internal sealed class ArmBatchAppliedPatch : MercyPatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(Player), nameof(Player.IkApply));

        [PatchPostfix]
        private static void Postfix(Player __instance)
        {
            if (!SurrenderRegistry.Any) return;
            if (!SurrenderRegistry.TryGet(__instance, out SurrenderState s)) return;
            s.IkMissed = 0;
            if (!s.PosePending) return;
            s.PosePending = false;
            if (s.Dead || s.IkQueuedFrame != Time.frameCount) return;
            ArmPosePatch.NoteWhere(s, 2);
            ArmPosePatch.Pose(__instance, s);
        }
    }

    // A hand's own bones (0 left, 1 right), found by the skeleton's names: the middle finger's
    // root (which way the fingers run), the thumb's root (which side the palm is), and the
    // forearm twist bones (Forearm2/Forearm3, the palm's parents) that share a wrist's roll.
    internal sealed class HandRig
    {
        internal readonly Transform[] Middle = new Transform[2], Thumb = new Transform[2], TwistA = new Transform[2], TwistB = new Transform[2];
        // 0.24.0: every finger bone [hand, digit 0..4, joint 0..2] (Fingers.cs).
        internal readonly Transform[,,] Digits = new Transform[2, 5, 3];
        internal readonly Quaternion[,,] FingerBase = new Quaternion[2, 5, 3], FingerLast = new Quaternion[2, 5, 3];
        internal bool FingerBaseSet, FingerWritten;
        internal int FingerAnim = -1;   // -1 not known yet, 1 the animator writes them, 0 nothing else does
        internal bool Ok(int hi) => Middle[hi] != null && Thumb[hi] != null;
    }

    internal static class ArmPose
    {
        private static bool _loggedFailure;

        internal const float WristMax = 80f;      // deg of wrist bend at most
        internal const float ThumbTilt = 27.7f;   // thumb root: 0.040 m to the side, 0.021 m palm-ward

        // Found once per surrender (null if the palms are missing); destroyed bones read as null.
        internal static HandRig HandsOf(Player p, SurrenderState s)
        {
            if (s.HandsLooked) return s.Hands;
            s.HandsLooked = true;
            PlayerBones b = p.PlayerBones;
            Transform lp = b?.LeftPalm, rp = b?.RightPalm;
            if (lp == null || rp == null) return null;
            var h = new HandRig();
            h.Middle[0] = Kneel.FindDeep(lp, "Base HumanLDigit31", 1);
            h.Thumb[0] = Kneel.FindDeep(lp, "Base HumanLDigit11", 1);
            h.Middle[1] = Kneel.FindDeep(rp, "Base HumanRDigit31", 1);
            h.Thumb[1] = Kneel.FindDeep(rp, "Base HumanRDigit11", 1);
            for (int i = 0; i < 2; i++)
            {
                Transform t3 = (i == 0 ? lp : rp).parent;
                string sd = i == 0 ? "L" : "R";
                if (t3 != null && t3.name == $"Base Human{sd}Forearm3" && t3.parent != null && t3.parent.name == $"Base Human{sd}Forearm2")
                { h.TwistB[i] = t3; h.TwistA[i] = t3.parent; }
            }
            Fingers.Find(h, lp, rp);
            s.Hands = h;
            if (!h.Ok(0) || !h.Ok(1))
                MercyPlugin.Log.LogWarning($"{s.Name}: no Digit31/Digit11 finger bones under the palms: wrists follow the forearms (no palm orientation)");
            return h;
        }

        // Lay the palm: fingers along `fingers`, the thumb towards `thumbDir`, the palm facing
        // `palmFaces`; the wrist bends at most WristMax from the forearm. Measured from the live
        // finger bones (no assumption about the palm bone's axes). A third of the roll about the
        // forearm on each twist bone, the rest (and all of the bend) at the wrist, so the wrist
        // doesn't candy-wrap. Blended from the current palm by ww. "Kneel test: brace palm flip"
        // (14. Debug) mirrors the thumb if this rig's palm turns out to be on the other side.
        internal static void SetWrist(Transform palm, Transform middle, Transform thumb, Transform ta, Transform tb,
                                      Vector3 foreDir, Vector3 fingers, Vector3 thumbDir, Vector3 palmFaces, float ww)
        {
            if (ww <= 0.001f || palm == null || middle == null || thumb == null) return;
            if (UMath.SqrMagnitude(foreDir) < 1e-6f || UMath.SqrMagnitude(fingers) < 1e-6f) return;
            Vector3 fW = UMath.Normalized(fingers);
            float bend = Vector3.Angle(foreDir, fW);
            if (bend > WristMax) fW = Vector3.Slerp(UMath.Normalized(foreDir), fW, WristMax / bend);
            Vector3 inward = Vector3.ProjectOnPlane(thumbDir, fW);
            if (UMath.SqrMagnitude(inward) < 1e-6f) return;
            inward.Normalize();
            Vector3 thumbWant = UMath.Add(UMath.Mul(inward, UMath.Cos(ThumbTilt * Mathf.Deg2Rad)), UMath.Mul(UMath.Normalized(palmFaces), UMath.Sin(ThumbTilt * Mathf.Deg2Rad)));
            if (Settings.KneelBracePalmFlip.Value) thumbWant = UMath.Neg(thumbWant);
            thumbWant = Vector3.ProjectOnPlane(thumbWant, fW);
            Vector3 fLive = UMath.Sub(middle.position, palm.position);
            Vector3 tLive = Vector3.ProjectOnPlane(UMath.Sub(thumb.position, palm.position), fLive);
            if (UMath.SqrMagnitude(thumbWant) < 1e-6f || UMath.SqrMagnitude(tLive) < 1e-8f || UMath.SqrMagnitude(fLive) < 1e-6f) return;
            Quaternion turn = Quaternion.LookRotation(fW, thumbWant) * Quaternion.Inverse(Quaternion.LookRotation(fLive, tLive));
            Quaternion want = Quaternion.Slerp(palm.rotation, turn * palm.rotation, ww);
            if (ta != null && tb != null)
            {
                Quaternion part = Quaternion.Slerp(UMath.QuaternionIdentity, TwistAbout(want * Quaternion.Inverse(palm.rotation), foreDir), 1f / 3f);
                ta.rotation = part * ta.rotation;
                tb.rotation = part * tb.rotation;
            }
            palm.rotation = want;
        }

        // The part of q that turns about axis (swing-twist decomposition).
        internal static Quaternion TwistAbout(Quaternion q, Vector3 axis)
        {
            Vector3 v = Vector3.Project(new Vector3(q.x, q.y, q.z), axis);
            float m = UMath.Sqrt(v.x * v.x + v.y * v.y + v.z * v.z + q.w * q.w);
            if (m < 1e-6f) return UMath.QuaternionIdentity;
            return new Quaternion(v.x / m, v.y / m, v.z / m, q.w / m);
        }

        // Each frame the animator has already written its pose. Each arm bone is turned
        // so it points where the pose wants it, then blended from the animated rotation
        // by the weight, so the raise is eased and breathing still shows at < 100%.
        //
        // Directions are built in the torso's own frame and bones are aimed by where their
        // child bone sits, so this needs no knowledge of the rig's local bone axes.
        //
        // The frame comes from the animated torso, not the world: right = the shoulder line,
        // up = ribcage to head. While he walks, the walk animation leans and twists the spine;
        // a world-upright frame (0.2.0-0.3.0) kept the arms pointing the same way regardless,
        // so they came loose from the shoulders. In the torso frame they move with him.
        internal static void Apply(Player player, SurrenderState s)
        {
            PlayerBones bones = player.PlayerBones;
            if (bones?.Upperarms == null || bones.Forearms == null || bones.Ribcage == null) return;

            try
            {
                if (!ArmFrame(player, bones, out Vector3 right, out Vector3 up, out Vector3 fwd, out float lean)) return;

                float w = s.Weight * Settings.PoseStrength.Value;
                Vector3 ribcage = bones.Ribcage.Original.position;

                int count = UMath.Min(bones.Upperarms.Length, bones.Forearms.Length);
                for (int i = 0; i < count; i++)
                {
                    Transform upper = bones.Upperarms[i];
                    Transform fore = bones.Forearms[i];
                    if (upper == null || fore == null) continue;

                    // Which side this arm is on, from where it actually is.
                    float side = UMath.Dot(UMath.Sub(upper.position, ribcage), right) >= 0f ? 1f : -1f;
                    Transform palm = side > 0f ? bones.RightPalm : bones.LeftPalm;
                    if (palm == null) continue;
                    // The left arm is handed to the game's middle-finger animation while it plays.
                    float armW = side < 0f ? w * (1f - s.GestureArm) : w;
                    if (armW <= 0.001f) continue;

                    Vector2 shake = Tremble(s, i);

                    float raise = (Settings.UpperArmRaise.Value + shake.x) * Mathf.Deg2Rad;
                    float ahead = Settings.UpperArmForward.Value * Mathf.Deg2Rad;
                    Vector3 outward = UMath.Mul(right, side);
                    Vector3 upperDir = UMath.Add(UMath.Mul((UMath.Add(UMath.Mul(outward, UMath.Cos(ahead)), UMath.Mul(fwd, UMath.Sin(ahead)))), UMath.Cos(raise)
)
, UMath.Mul(up, UMath.Sin(raise)));

                    // Forearm starts straight up, tips forward about the body's right
                    // axis, then in towards the head about its forward axis.
                    // 1.1.1: the wave swings the left forearm side to side about his forward axis
                    // (Gestures.WaveAngle; 0 unless he is waving).
                    // ForearmInward x side turns it in towards his head, so outward is the other sign.
                    float wave = side < 0f ? Gestures.WaveAngle(s) : 0f;
                    Vector3 foreDir =
                        Quaternion.AngleAxis((Settings.ForearmInward.Value + shake.y - wave) * side, fwd) *
                        Quaternion.AngleAxis(Settings.ForearmForward.Value + shake.y * 0.5f, right) * up;

                    PoseArm(upper, fore, palm, upperDir, foreDir, s, side > 0f ? 1 : 0, armW, 1f);

                    float twist = Settings.ForearmTwist.Value * side * armW;
                    if (twist != 0f)
                        fore.rotation = Quaternion.AngleAxis(twist, UMath.Sub(palm.position, fore.position)) * fore.rotation;

                    // Palms to the captor, fingers up along the forearm, thumbs towards the head:
                    // with the arm's roll now its own, the wrist is set too (before, the palm
                    // faced wherever the swings left it; the hands-behind-head move starts here).
                    HandRig hr = HandsOf(player, s);
                    int hi = side > 0f ? 1 : 0;
                    if (hr != null && hr.Ok(hi))
                        SetWrist(palm, hr.Middle[hi], hr.Thumb[hi], hr.TwistA[hi], hr.TwistB[hi],
                                 UMath.Sub(palm.position, fore.position), foreDir, UMath.Neg(outward), fwd, armW);
                }
                if (!s.PoseLogged && s.Weight >= 1f && s.HeadHands <= 0f && w >= 0.999f) LogPose(player, bones, s, lean);
            }
            catch (System.Exception e)
            {
                if (!_loggedFailure)
                {
                    _loggedFailure = true;
                    MercyPlugin.Log.LogError($"Arm pose failed (logged once): {e}");
                }
            }
        }

        // 0.22.0: the hands-up arms' frame. right: the shoulder line (TorsoFrame: it turns, twists and
        // tilts sideways with his chest, so the arms stay on his shoulders through a turn or a look);
        // up: blended from the torso's ribcage-to-head towards gravity by "Arms: stay upright".
        // The torso's up leans forward with EFT's idle stance and more on his knees, and every degree
        // of it tipped the forearms forward and dropped the hands (offline, tools/armsim/armsim3.py:
        // at 20-30 deg of lean the 0.21.0 pose had the forearms 33-43 deg off vertical and the palms
        // 4-8 cm below the top of the head: the half-raised look). lean: the torso's forward lean
        // (deg), for the pose log.
        internal static bool ArmFrame(Player player, PlayerBones bones, out Vector3 right, out Vector3 up, out Vector3 fwd, out float lean)
        {
            lean = 0f;
            if (!TorsoFrame(player, bones, out right, out up, out fwd)) return false;
            Vector3 g = Vector3.ProjectOnPlane(UMath.Vector3Up, right);
            if (UMath.SqrMagnitude(g) < 0.25f) return true;   // lying on his side: the torso frame as it is
            g.Normalize();
            lean = Vector3.SignedAngle(g, up, right);
            float k = UMath.Clamp01(Settings.ArmUpright.Value);
            if (k <= 0f) return true;
            up = UMath.Normalized(Vector3.Slerp(up, g, k));
            fwd = UMath.Cross(right, up);
            return true;
        }

        // Once per surrender, when the raise has finished: where the hands actually are (the
        // offline numbers are for a reference skeleton; this is the bot's own, in his kit).
        private static void LogPose(Player player, PlayerBones bones, SurrenderState s, float lean)
        {
            s.PoseLogged = true;
            if (!Settings.LogDecisions.Value && !Settings.VerboseLogs.Value) return;
            Transform head = bones.Head?.Original;
            if (head == null || bones.RightPalm == null || bones.LeftPalm == null || bones.Forearms == null || bones.Forearms.Length < 2) return;
            float top = head.position.y + Settings.HandsAboveNeck.Value + 0.10f;   // the skull sphere's top (Kneel.HeadRadius)
            float hl = bones.LeftPalm.position.y - top, hr = bones.RightPalm.position.y - top;
            Transform f0 = bones.Forearms[0], f1 = bones.Forearms[1];
            if (f0 == null || f1 == null) return;
            // Which forearm is which: the one nearer each palm (the array's order isn't assumed).
            if (UMath.SqrMagnitude((UMath.Sub(f0.position, bones.LeftPalm.position))) > UMath.SqrMagnitude((UMath.Sub(f1.position, bones.LeftPalm.position)))) { Transform t = f0; f0 = f1; f1 = t; }
            float vl = Vector3.Angle(UMath.Sub(bones.LeftPalm.position, f0.position), UMath.Vector3Up);
            float vr = Vector3.Angle(UMath.Sub(bones.RightPalm.position, f1.position), UMath.Vector3Up);
            Vector3 hc = head.position; hc.y = 0f;
            Vector3 pl = bones.LeftPalm.position; pl.y = 0f;
            Vector3 pr = bones.RightPalm.position; pr.y = 0f;
            MercyPlugin.Log.LogInfo($"{s.Name}: hands-up pose: wrists {hl * 100f:+0;-0} / {hr * 100f:+0;-0} cm against the top of his head (left/right), " +
                $"forearms {vl:0} / {vr:0} deg off vertical, {UMath.Distance(pl, hc) * 100f:0} / {UMath.Distance(pr, hc) * 100f:0} cm out from his head; " +
                $"torso lean {lean:0} deg ({(Kneel.Active(s) ? "kneeling" : "standing")}, upright {Settings.ArmUpright.Value:0.00})");
        }

        // right: along the shoulders (both upper arms), signed to match the body's right;
        // up: ribcage to head, made square to right; fwd: right x up. Falls back to the body's
        // yaw frame if the bones are missing or degenerate.
        internal static bool TorsoFrame(Player player, PlayerBones bones, out Vector3 right, out Vector3 up, out Vector3 fwd)
        {
            Transform body = player.Transform.Original;
            Vector3 bodyRight = body.right;
            right = bodyRight;
            up = UMath.Vector3Up;
            fwd = UMath.Normalized(Vector3.ProjectOnPlane(body.forward, UMath.Vector3Up));

            Transform head = bones.Head?.Original;
            if (bones.Upperarms.Length >= 2 && bones.Upperarms[0] != null && bones.Upperarms[1] != null && head != null)
            {
                Vector3 shoulders = UMath.Sub(bones.Upperarms[1].position, bones.Upperarms[0].position);
                if (UMath.Dot(shoulders, bodyRight) < 0f) shoulders = UMath.Neg(shoulders);
                Vector3 spine = UMath.Sub(head.position, bones.Ribcage.Original.position);
                if (UMath.SqrMagnitude(shoulders) > 1e-4f && UMath.SqrMagnitude(spine) > 1e-4f)
                {
                    Vector3 r = UMath.Normalized(shoulders);
                    Vector3 u = UMath.Normalized(Vector3.ProjectOnPlane(spine, r));
                    if (UMath.SqrMagnitude(u) > 0.5f)
                    {
                        right = r;
                        up = u;
                        fwd = UMath.Cross(right, up);
                        return true;
                    }
                }
            }
            if (UMath.SqrMagnitude(fwd) < 0.5f) return false;
            right = UMath.Cross(UMath.Vector3Up, fwd);
            return true;
        }

        // ---- arm rotations with roll (0.13.1) ---------------------------------------------
        //
        // Aim (below) is a swing: FromToRotation turns the bone the shortest way and leaves its
        // roll to chance. Swung from the animator's hanging arm to hands-up (100-170 deg of
        // forearm swing) and on to the back of the head, each bone's roll drifts on its own:
        // offline (tools/armsim/armsim.py) the forearm ended ~120 deg rolled against the upper
        // arm's hinge behind the head, the upper arm bending ~80 deg off its own hinge: the
        // twisted arms. Hands-up alone carried ~30 deg of it.
        //
        // The cure needs each bone's elbow hinge in its own local space. The rig's bone axes are
        // not assumed: they are measured once from the game's pose (any frame where the elbow is
        // bent 20-160 deg, before anything of ours writes the bones), as the normal of the plane
        // shoulder-elbow-wrist. Then a bone's full rotation follows from (direction, hinge):
        // R = LookRotation(dir, hinge) * Inverse(LookRotation(localAlong, localHinge)).
        // Upper arm and forearm share the hinge, so the elbow is a pure hinge (no twist).

        internal static void MeasureAxes(Player player, SurrenderState s)
        {
            PlayerBones b = player.PlayerBones;
            if (b?.Upperarms == null || b.Forearms == null || b.Ribcage == null) return;
            if (s.ArmAxisTries > 600) return;   // ~10 s of straight arms: keep the swing fallback
            s.ArmAxisTries++;
            if (!TorsoFrame(player, b, out Vector3 right, out _, out _)) return;
            Vector3 ribcage = b.Ribcage.Original.position;
            int count = UMath.Min(b.Upperarms.Length, b.Forearms.Length);
            for (int i = 0; i < count; i++)
            {
                Transform upper = b.Upperarms[i], fore = b.Forearms[i];
                if (upper == null || fore == null) continue;
                int hi = UMath.Dot(UMath.Sub(upper.position, ribcage), right) >= 0f ? 1 : 0;
                if (s.ArmAxisOk[hi]) continue;
                Transform palm = hi == 1 ? b.RightPalm : b.LeftPalm;
                if (palm == null) continue;
                Vector3 u = UMath.Sub(fore.position, upper.position), f = UMath.Sub(palm.position, fore.position);
                if (UMath.SqrMagnitude(u) < 1e-4f || UMath.SqrMagnitude(f) < 1e-4f) continue;
                float flex = Vector3.Angle(u, f);
                if (flex < 20f || flex > 160f) continue;
                Vector3 hinge = UMath.Normalized(UMath.Cross(u, f));
                Quaternion iu = Quaternion.Inverse(upper.rotation), ifo = Quaternion.Inverse(fore.rotation);
                s.ArmUpAlong[hi] = iu * UMath.Normalized(u);
                s.ArmUpHinge[hi] = iu * hinge;
                s.ArmForeAlong[hi] = ifo * UMath.Normalized(f);
                s.ArmForeHinge[hi] = ifo * hinge;
                s.ArmAxisOk[hi] = true;
                if (Settings.VerboseLogs.Value || Settings.LogKneel.Value)
                    MercyPlugin.Log.LogInfo($"{s.Name}: {(hi == 1 ? "right" : "left")} arm hinge measured from the game's pose (elbow bent {flex:0} deg); arms posed with roll");
            }
        }

        // Pose one arm along two world directions (upper arm, forearm) as full rotations.
        // roll 0..1: how much of the measured hinge roll to take (1 = the arm's own hinge;
        // 0 = keep the roll the bones have now, carried rigidly to the new directions).
        // Blended from the bones' current rotations by w. Falls back to swings (Aim) where a
        // hinge is undefined (arm straight, or axes not measured yet).
        internal static void PoseArm(Transform upper, Transform fore, Transform palm, Vector3 upperDir, Vector3 foreDir, SurrenderState s, int hi, float w, float roll)
        {
            if (w <= 0f) return;
            Vector3 hn = UMath.Cross(upperDir, foreDir);
            Vector3 cu = UMath.Sub(fore.position, upper.position), cf = UMath.Sub(palm.position, fore.position);
            Vector3 hc = UMath.Cross(cu, cf);
            if (UMath.SqrMagnitude(hn) < 1e-6f || UMath.SqrMagnitude(upperDir) < 1e-6f || UMath.SqrMagnitude(foreDir) < 1e-6f || UMath.SqrMagnitude(cu) < 1e-6f || UMath.SqrMagnitude(cf) < 1e-6f)
            {
                Aim(upper, fore, upperDir, w);
                Aim(fore, palm, foreDir, w);
                return;
            }
            bool abs = s != null && s.ArmAxisOk[hi] && roll > 0f;
            Quaternion lookU = Quaternion.LookRotation(upperDir, hn);
            // Carried rigidly (keeps today's roll): needs the current bend plane.
            Quaternion relU = UMath.SqrMagnitude(hc) > 1e-6f
                ? lookU * Quaternion.Inverse(Quaternion.LookRotation(cu, hc)) * upper.rotation
                : Quaternion.FromToRotation(cu, upperDir) * upper.rotation;
            Quaternion wantU = abs
                ? Quaternion.Slerp(relU, lookU * Quaternion.Inverse(Quaternion.LookRotation(s.ArmUpAlong[hi], s.ArmUpHinge[hi])), roll)
                : relU;
            upper.rotation = Quaternion.Slerp(upper.rotation, wantU, w);

            // The forearm, from where the upper arm put it.
            cu = UMath.Sub(fore.position, upper.position);
            cf = UMath.Sub(palm.position, fore.position);
            hc = UMath.Cross(cu, cf);
            if (UMath.SqrMagnitude(cf) < 1e-6f) return;
            Quaternion lookF = Quaternion.LookRotation(foreDir, hn);
            Quaternion relF = UMath.SqrMagnitude(hc) > 1e-6f
                ? lookF * Quaternion.Inverse(Quaternion.LookRotation(cf, hc)) * fore.rotation
                : Quaternion.FromToRotation(cf, foreDir) * fore.rotation;
            Quaternion wantF = abs
                ? Quaternion.Slerp(relF, lookF * Quaternion.Inverse(Quaternion.LookRotation(s.ArmForeAlong[hi], s.ArmForeHinge[hi])), roll)
                : relF;
            fore.rotation = Quaternion.Slerp(fore.rotation, wantF, w);
        }

        // Turn `bone` so the direction to `child` matches `desired`, blended by w.
        internal static void Aim(Transform bone, Transform child, Vector3 desired, float w)
        {
            Vector3 current = UMath.Sub(child.position, bone.position);
            if (UMath.SqrMagnitude(current) < 1e-6f) return;
            Quaternion target = Quaternion.FromToRotation(current, desired) * bone.rotation;
            bone.rotation = Quaternion.Slerp(bone.rotation, target, w);
        }

        // Smooth noise, centred on zero, in degrees. Per-bot seed and per-arm offset so
        // arms and bots don't shake in step.
        private static Vector2 Tremble(SurrenderState s, int arm)
        {
            float amp = Presence.Neutral ? 0f : Settings.TrembleDegrees.Value * Presence.Tremble(s);
            if (amp <= 0f) return UMath.Vector2Zero;
            float t = Time.time * Settings.TrembleSpeed.Value + s.Seed + arm * 13.7f;
            return UMath.Mul(new Vector2(Mathf.PerlinNoise(t, 0.5f) - 0.5f, Mathf.PerlinNoise(0.5f, t) - 0.5f), (2f * amp));
        }
    }
}
