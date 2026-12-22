using SPTushonka.Reflection.Patching;
using System.Reflection;
using EFT;
using EFT.AnimatedInteractionsSubsystem;
using HarmonyLib;
using UnityEngine;

namespace Mercy
{
    // Body gestures while held. Only one owns the body at a time.
    //   Wiggle:  the game's lean, left-right, hands up.
    //   Defiant: the game's middle finger, EInteraction.GetOffGesture. The game itself treats
    //            it as that (BotGesture.ApplyRequest: GESTUS_FUCK_TO_SHOOT, EBotEnemyCause
    //            .fuckGestus). Its third-person clip, tp_gesture_04_getoff (player_anim_controller
    //            bundle), moves the LEFT arm and every left finger (palm 86 deg, fingers 60-125
    //            deg); the right fingers don't move and the right arm only ~20 deg. So the left
    //            arm is handed to the game's animation for the gesture and our pose keeps the
    //            right hand up (ArmPose runs after the animator and IK every frame).
    //   Wave:    1.1.1 (Joel): ours, on the raised left arm (ArmPose.Apply: WaveAngle swings the
    //            forearm side to side about his forward axis, the right hand stays up). The game's
    //            friendly gesture (EInteraction.FriendlyGesture, tp_gesture_03_friendly) was tried
    //            first: with empty hands it drops the left hand to the belt for 1.3 s and it snaps
    //            back up at the end (Joel's raid 2026-12-20: "hand goes down, then resets, then goes
    //            back up"). The prisoner's own choice: one roll per surrender, timid men more, bold
    //            men and a defiant demeanor less, never in a surrender where he chose the middle finger.
    internal enum GestureKind { None, Wiggle, Defiant, Wave }

    // The lean, verified in Assembly-CSharp (0.16.9):
    //   MovementContext.SetTilt(t) only stores _tilt (clamped to +-5) and raises OnTiltChanged.
    //   MovementContext.ManualUpdate -> SmoothTilt(dt) eases SmoothedTilt towards _tilt (the
    //   game's own inertia) and SmoothedTilt drives the animator's tilt parameter. Nothing in
    //   it moves the body, the capsule or the NavMesh position.
    // SAIN's LeanClass calls SetTilt every tick for any bot with an enemy, layer active or
    // not, so while a bot holds his hands up this prefix replaces _tilt with ours right before
    // the game reads it. MovementContext.ManualUpdate returns early for the dead, so this
    // never runs on a corpse.
    internal sealed class TiltPatch : MercyPatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(MovementContext), nameof(MovementContext.SmoothTilt));

        [PatchPrefix]
        private static void Prefix(MovementContext __instance)
        {
            if (!SurrenderRegistry.Any) return;
            Player player = __instance._player;
            if (player == null) return;
            long t0 = Perf.Begin();
            if (SurrenderRegistry.TryGet(player, out SurrenderState s) && Gestures.OwnsTilt(s))
                __instance._tilt = Gestures.DesiredTilt(s);
            Perf.End(Perf.Sec.Tilt, t0);
        }
    }

    internal static class Gestures
    {
        private const float MaxTilt = 5f;           // MovementContext clamps to +-5
        private const float FacingTolerance = 35f;  // degrees between his look and the captor
        private const float CheckEvery = 0.2f;      // start conditions (with sphere casts)
        private const float StartTimeout = 0.6f;    // the game must have started the gesture by then
        private const float DefiantMaxTime = 3f;    // clip is 1.23 s; safety cap
        internal const float WaveTime = 1.4f;       // 1.1.1: the whole wave, eased in and out
        private const float WaveSwings = 3f;        // full side-to-side swings in WaveTime
        private const float WaveDeg = 20f;          // forearm swing either side of its centre
        private const float WaveOut = 14f;          // the swing's centre, out from the head (no hand through it)

        // 1.1.1: the left forearm's swing OUTWARD from the hands-up pose (deg about his forward axis)
        // this frame, -6..+34 at full swing; 0 when not waving. ArmPose turns it into the arm's side.
        internal static float WaveAngle(SurrenderState s)
        {
            if (s.Gesture != GestureKind.Wave) return 0f;
            float t = Time.time - s.GestureStart;
            if (t <= 0f || t >= WaveTime) return 0f;
            float env = UMath.SmoothStep(0f, 1f, UMath.Clamp01(t / 0.2f)) * UMath.SmoothStep(0f, 1f, UMath.Clamp01((WaveTime - t) / 0.25f));
            return env * (WaveOut + WaveDeg * UMath.Sin(2f * Mathf.PI * WaveSwings * t / WaveTime));
        }
        private static readonly float[] ClearHeights = { 1.35f, 1.65f };

        internal static bool OwnsTilt(SurrenderState s) =>
            Settings.Enabled.Value && s.Phase == Phase.HandsUp && !s.Suspended && !s.Dead && s.Bot != null;

        internal static float DesiredTilt(SurrenderState s)
        {
            if (s.Gesture != GestureKind.Wiggle) return 0f;
            float t = Time.time - s.GestureStart;
            int swing = UMath.FloorToInt(t / UMath.Max(0.05f, Settings.WiggleSwingSeconds.Value));
            if (swing < 0 || swing >= Settings.WiggleSwings.Value) return 0f;
            float side = swing % 2 == 0 ? s.GestureSign : -s.GestureSign;
            return side * UMath.Clamp01(Settings.WiggleStrength.Value) * MaxTilt;
        }

        private static float WiggleDuration => Settings.WiggleSwings.Value * Settings.WiggleSwingSeconds.Value;

        private static void Log(SurrenderState s, string msg)
        {
            if (Settings.LogGestures.Value) MercyPlugin.Log.LogInfo($"{s.Name}: {msg}");
        }

        // ---- wiggle sampling --------------------------------------------------------------

        // A moment where a wiggle would make sense. One roll per opportunity, at most one roll
        // per WiggleSampleGap, and a chosen wiggle starts the per-bot cooldown (kept in the
        // raid history, so recapturing him doesn't reset it). Frequent calls can't add up.
        internal static void Opportunity(SurrenderState s, string when)
        {
            if (!Settings.Wiggle.Value || s.Bot == null || s.Dead || s.Phase != Phase.HandsUp) return;
            float now = Time.time;
            if (s.Gesture != GestureKind.None || s.WigglePendingUntil > now) return;
            if (now < s.NextWiggleSample) return;
            s.NextWiggleSample = now + Settings.WiggleSampleGap.Value;

            BotHistory h = SurrenderRegistry.HistoryOf(s.Bot);
            if (now < h.WiggleCooldownUntil)
            {
                if (Settings.VerboseLogs.Value) Log(s, $"wiggle opportunity ({when}) skipped: cooldown {h.WiggleCooldownUntil - now:0} s");
                return;
            }

            float pers = WigglePersonality(s.Personality);
            float nerve = 1.3f - 0.6f * s.Nerve;
            float chance = UMath.Min(Settings.WiggleMaxChance.Value, Settings.WiggleChance.Value * pers * nerve);
            float roll = Dice.Value;
            bool chosen = roll < chance;
            if (Settings.LogGestures.Value)
                Log(s, $"wiggle opportunity ({when}): base {Settings.WiggleChance.Value:0.00} x personality {pers:0.0} x nerve {nerve:0.00} " +
                       $"= {chance:0.00} (max {Settings.WiggleMaxChance.Value:0.00}), roll {roll:0.00} -> {(chosen ? "will wiggle" : "no")}");
            if (!chosen) return;
            h.WiggleCooldownUntil = now + Settings.WiggleCooldown.Value;
            s.WigglePendingUntil = now + Settings.WiggleWindow.Value;
        }

        // Appeasing personalities wiggle more, bold ones less.
        private static float WigglePersonality(string p)
        {
            switch (p)
            {
                case "Coward": return 1.6f;
                case "Timmy": return 1.5f;
                case "Rat": return 1.2f;
                case "Chad": return 0.7f;
                case "SnappingTurtle": return 0.6f;
                case "GigaChad": return 0.4f;
                case "Wreckless": return 0.3f;
                default: return 1f;
            }
        }

        // ---- middle finger sampling -------------------------------------------------------

        // Bold personalities more, timid ones less.
        private static float DefiantPersonality(string p)
        {
            switch (p)
            {
                case "Wreckless": return 2f;
                case "GigaChad": return 1.8f;
                case "Chad": return 1.5f;
                case "SnappingTurtle": return 1.3f;
                case "Rat": return 0.6f;
                case "Timmy": return 0.4f;
                case "Coward": return 0.3f;
                default: return 1f;
            }
        }

        // Exactly one roll per surrender, at a random moment after he settles. A failed roll
        // means no attempt this encounter; a chosen one starts the per-bot cooldown (kept
        // across recaptures) at once, whether or not a moment comes up to do it.
        //   chance = min(max, base x (1 + influence x (personality x (0.5 + nerve) - 1)))
        private static void RollDefiant(SurrenderState s)
        {
            if (!Settings.Defiant.Value) return;
            float now = Time.time;
            BotHistory h = SurrenderRegistry.HistoryOf(s.Bot);
            if (now < h.DefiantCooldownUntil)
            {
                if (Settings.VerboseLogs.Value) Log(s, $"middle finger: cooldown {h.DefiantCooldownUntil - now:0} s, no roll");
                return;
            }
            float bias = DefiantPersonality(s.Personality) * (0.5f + s.Nerve);
            float factor = 1f + Settings.DefiantInfluence.Value * (bias - 1f);
            float chance = UMath.Clamp01(UMath.Min(Settings.DefiantMaxChance.Value, Settings.DefiantChance.Value * factor));
            float roll = Dice.Value;
            bool chosen = roll < chance;
            if (Settings.LogGestures.Value)
                Log(s, $"middle finger roll: base {Settings.DefiantChance.Value:0.00} x {factor:0.00} (personality/nerve {bias:0.00}) = {chance:0.000} " +
                       $"(max {Settings.DefiantMaxChance.Value:0.00}), roll {roll:0.000} -> {(chosen ? "will" : "no")}");
            if (!chosen) return;
            h.DefiantCooldownUntil = now + Settings.DefiantCooldown.Value;
            s.DefiantPendingUntil = now + Settings.DefiantWindow.Value;
            s.DefiantChosen = true;
        }

        // ---- wave sampling (1.1.1) ---------------------------------------------------------

        // Timid personalities more, bold ones less (the middle finger's table turned round).
        private static float WavePersonality(string p)
        {
            switch (p)
            {
                case "Timmy": return 1.8f;
                case "Coward": return 1.5f;
                case "Rat": return 1.1f;
                case "Chad": return 0.6f;
                case "SnappingTurtle": return 0.5f;
                case "Wreckless": return 0.4f;
                case "GigaChad": return 0.4f;
                default: return 1f;
            }
        }

        // One roll per surrender, after the middle finger's moment; none if he chose the finger.
        //   chance = min(max, base x personality x (1.2 - 0.4 x nerve) x (0.3 if defiant demeanor))
        private static void RollWave(SurrenderState s)
        {
            if (!Settings.Wave.Value) return;
            float now = Time.time;
            BotHistory h = SurrenderRegistry.HistoryOf(s.Bot);
            if (s.DefiantChosen) return;   // he chose to flip you off this surrender
            if (now < h.WaveCooldownUntil)
            {
                if (Settings.VerboseLogs.Value) Log(s, $"wave: cooldown {h.WaveCooldownUntil - now:0} s, no roll");
                return;
            }
            float pers = WavePersonality(s.Personality);
            float nerve = 1.2f - 0.4f * s.Nerve;
            float demeanor = Presence.Defiant(s) ? 0.3f : 1f;
            float chance = UMath.Clamp01(UMath.Min(Settings.WaveMaxChance.Value, Settings.WaveChance.Value * pers * nerve * demeanor));
            float roll = Dice.Value;
            bool chosen = roll < chance;
            if (Settings.LogGestures.Value)
                Log(s, $"wave roll: base {Settings.WaveChance.Value:0.00} x personality {pers:0.0} x nerve {nerve:0.00} x demeanor {demeanor:0.0} = {chance:0.000} " +
                       $"(max {Settings.WaveMaxChance.Value:0.00}), roll {roll:0.000} -> {(chosen ? "will wave" : "no")}");
            if (!chosen) return;
            h.WaveCooldownUntil = now + Settings.WaveCooldown.Value;
            s.WavePendingUntil = now + Settings.WaveWindow.Value;
        }

        // Debug "Test: wave key": a wave now, no roll, no cooldown.
        internal static string DebugWave(SurrenderState s)
        {
            if (s.Phase != Phase.HandsUp) return "isn't holding his hands up";
            if (s.Gesture != GestureKind.None) return $"is already doing a gesture ({s.Gesture})";
            s.DefiantPendingUntil = -1f;
            s.WigglePendingUntil = -1f;
            s.WavePendingUntil = Time.time + Settings.WaveWindow.Value;
            s.GestureCheckAt = 0f;
            return $"will wave as soon as he can (within {Settings.WaveWindow.Value:0} s; a skip says why in the log)";
        }

        // ---- per frame --------------------------------------------------------------------

        // Every frame for every held bot (SurrenderRegistry.Tick). Cheap unless a gesture is
        // pending (start checks at most 5x a second) or running.
        internal static void Update(SurrenderState s)
        {
            if (s.Bot == null || s.Dead) return;
            float now = Time.time;

            // The left arm's hand-over to the game's gesture eases in and out.
            float armTarget = s.Gesture == GestureKind.Defiant ? 1f : 0f;
            if (s.GestureArm != armTarget)
                s.GestureArm = UMath.MoveTowards(s.GestureArm, armTarget, Time.deltaTime / UMath.Max(0.01f, Settings.GestureBlend.Value));

            if (s.Phase != Phase.HandsUp) return;

            // Moments for the two rolls, measured from when his arms are fully up.
            if (s.ArmsUp && s.Progress >= 1f && !s.DropPending)
            {
                if (!s.SettledSampled)
                {
                    if (s.SettledAt < 0f) s.SettledAt = now + Settings.Between(Settings.WiggleDelayMin, Settings.WiggleDelayMax);
                    else if (now >= s.SettledAt) { s.SettledSampled = true; Opportunity(s, "settled with his hands up"); }
                }
                if (!s.DefiantSampled)
                {
                    if (s.DefiantAt < 0f) s.DefiantAt = now + Settings.Between(Settings.DefiantDelayMin, Settings.DefiantDelayMax);
                    else if (now >= s.DefiantAt) { s.DefiantSampled = true; RollDefiant(s); }
                }
                // 1.1.1: the wave is rolled after the middle finger's moment, and not at all in a
                // surrender where he chose to flip you off.
                if (!s.WaveSampled && s.DefiantSampled)
                {
                    if (s.WaveAt < 0f) s.WaveAt = now + Settings.Between(Settings.WaveDelayMin, Settings.WaveDelayMax);
                    else if (now >= s.WaveAt) { s.WaveSampled = true; RollWave(s); }
                }
            }

            switch (s.Gesture)
            {
                case GestureKind.Wiggle: UpdateWiggle(s, now); return;
                case GestureKind.Defiant: UpdateArmGesture(s, now, "middle finger"); return;
                case GestureKind.Wave: UpdateWave(s, now); return;
            }

            // Nothing running: a pending gesture starts when the moment is right. One at a time.
            if (s.DefiantPendingUntil >= 0f) TryStartDefiant(s, now);
            else if (s.WavePendingUntil >= 0f) TryStartWave(s, now);
            else if (s.WigglePendingUntil >= 0f) TryStartWiggle(s, now);
        }

        private static void UpdateWiggle(SurrenderState s, float now)
        {
            if (!StillValid(s, out string why)) { Cancel(s, why); return; }
            if (now - s.GestureStart < WiggleDuration) return;
            s.Gesture = GestureKind.None;
            Log(s, "wiggle done, back upright");
        }

        private static void UpdateArmGesture(SurrenderState s, float now, string what)
        {
            if (!StillValid(s, out string why)) { Cancel(s, why); return; }
            IAnimatedInteractions ai = Interactions(s.Bot);
            bool playing = ai != null && ai.IsInteractionPlaying;
            float t = now - s.GestureStart;
            if (!s.GestureConfirmed)
            {
                if (playing) { s.GestureConfirmed = true; return; }
                if (t < StartTimeout) return;
                s.Gesture = GestureKind.None;
                Log(s, $"{what}: the game didn't start the gesture (animator busy?), skipped");
                return;
            }
            if (playing && t < DefiantMaxTime) return;
            s.Gesture = GestureKind.None;
            Log(s, $"{what} done ({t:0.0} s), left hand back up");
        }

        private static void UpdateWave(SurrenderState s, float now)
        {
            if (!StillValid(s, out string why)) { Cancel(s, why); return; }
            if (now - s.GestureStart < WaveTime) return;
            s.Gesture = GestureKind.None;
            Log(s, "wave done, left hand still up");
        }

        private static void TryStartWiggle(SurrenderState s, float now)
        {
            if (now > s.WigglePendingUntil)
            {
                s.WigglePendingUntil = -1f;
                Log(s, $"wiggle skipped: no suitable moment within {Settings.WiggleWindow.Value:0} s ({s.GestureBlock})");
                return;
            }
            if (now < s.GestureCheckAt) return;
            s.GestureCheckAt = now + CheckEvery;
            if (!CanStart(s, needsRoom: true, out s.GestureBlock)) return;

            s.WigglePendingUntil = -1f;
            s.Gesture = GestureKind.Wiggle;
            s.GestureStart = now;
            s.GestureSign = Dice.Value < 0.5f ? -1f : 1f;
            Log(s, $"wiggle starts ({Settings.WiggleSwings.Value} x {Settings.WiggleSwingSeconds.Value:0.00} s, strength {Settings.WiggleStrength.Value:0.00})");
        }

        private static void TryStartDefiant(SurrenderState s, float now)
        {
            if (now > s.DefiantPendingUntil)
            {
                s.DefiantPendingUntil = -1f;
                Log(s, $"middle finger skipped: no suitable moment within {Settings.DefiantWindow.Value:0} s ({s.GestureBlock})");
                return;
            }
            if (now < s.GestureCheckAt) return;
            s.GestureCheckAt = now + CheckEvery;
            if (!CanStart(s, needsRoom: false, out s.GestureBlock)) return;
            if (!ArmGestureReady(s)) return;
            s.DefiantPendingUntil = -1f;
            StartArmGesture(s, now, GestureKind.Defiant, EInteraction.GetOffGesture);
            Log(s, "middle finger starts (left hand; right hand stays up)");
        }

        // 1.1.1: the wave, started like the middle finger.
        private static void TryStartWave(SurrenderState s, float now)
        {
            if (now > s.WavePendingUntil)
            {
                s.WavePendingUntil = -1f;
                Log(s, $"wave skipped: no suitable moment within {Settings.WaveWindow.Value:0} s ({s.GestureBlock})");
                return;
            }
            if (now < s.GestureCheckAt) return;
            s.GestureCheckAt = now + CheckEvery;
            if (!CanStart(s, needsRoom: false, out s.GestureBlock)) return;
            if (!s.LastCovered) { s.GestureBlock = "you're not watching him"; return; }
            s.WavePendingUntil = -1f;
            s.Gesture = GestureKind.Wave;
            s.GestureStart = now;
            Log(s, $"waves to {Restraint.Name(s.Captor)} (left hand, {WaveSwings:0} swings in {WaveTime:0.0} s; right hand stays up)");
        }

        private static bool ArmGestureReady(SurrenderState s)
        {
            Player bot = s.Bot;
            // The game's own preconditions in MovementContext.SetInteractInHands, checked first so
            // a refusal is a logged skip, not a silent no-op: hands animator idle, not sprinting,
            // and the full skeleton (on a simplified one the game plays a door push instead).
            if (bot.UsedSimplifiedSkeleton) { s.GestureBlock = "simplified skeleton (far away)"; return false; }
            var fa = bot.HandsController?.FirearmsAnimator;
            if (fa == null || !fa.IsIdling()) { s.GestureBlock = "hands animator busy"; return false; }
            IAnimatedInteractions ai = Interactions(bot);
            if (ai == null) { s.GestureBlock = "no interaction animator"; return false; }
            if (ai.IsInteractionPlaying || !ai.CanInteract) { s.GestureBlock = "another interaction playing"; return false; }
            if (!s.LastCovered) { s.GestureBlock = "you're not watching him"; return false; }
            return true;
        }

        private static void StartArmGesture(SurrenderState s, float now, GestureKind kind, EInteraction gesture)
        {
            Player bot = s.Bot;
            s.Gesture = kind;
            s.GestureStart = now;
            s.GestureConfirmed = false;
            // The bot path (BotGesture.TryGestus): body animator only. Unlike
            // Player.ShowGesture / HandsController.ShowGesture it raises no
            // GlobalEventDispatcher.ShowGesture, so no bot "receives" it and nobody turns
            // hostile over it (LocalPlayer.OnAnimatedInteraction is empty). No item, no
            // hands change: RemoveLeftHandItem has nothing to remove with empty hands.
            bot.MovementContext.SetInteractInHands(gesture);
        }

        private static IAnimatedInteractions Interactions(Player bot) =>
            bot?.MovementContext?.PlayerAnimator?.AnimatedInteractions;

        // Standing still, arms fully up, hands empty and settled, nothing being dropped,
        // facing the captor who can see him; for a wiggle also upright with room to lean.
        private static bool CanStart(SurrenderState s, bool needsRoom, out string why)
        {
            Player bot = s.Bot;
            if (!StillValid(s, out why)) return false;
            if (needsRoom && bot.PoseLevel < 0.85f) { why = "not standing"; return false; }
            if (s.DropPending || s.HandsPending) { why = "hands still busy"; return false; }
            if (s.Order == Order.Follow) { why = "following you"; return false; }
            if (s.OrderedMove || s.Treating) { why = s.Treating ? "treating his wounds" : "walking where he was told"; return false; }
            Player captor = s.Captor;
            if (!Perception.Alive(captor)) { why = "no captor"; return false; }
            Vector3 look = bot.LookDirection; look.y = 0f;
            Vector3 to = UMath.Sub(captor.Position, bot.Position); to.y = 0f;
            if (UMath.SqrMagnitude(look) < 1e-4f || Vector3.Angle(look, to) > FacingTolerance) { why = "not facing you yet"; return false; }
            if (!Perception.LineClear(Perception.Eye(bot), Perception.Eye(captor))) { why = "you can't see him"; return false; }
            if (needsRoom && !Clear(bot, out why)) return false;
            why = null;
            return true;
        }

        // What must hold for the whole gesture; anything else interrupts it.
        private static bool StillValid(SurrenderState s, out string why)
        {
            Player bot = s.Bot;
            why = null;
            if (s.Dead || !Perception.Alive(bot)) { why = "dead"; return false; }
            if (s.Phase != Phase.HandsUp) { why = $"now {s.Phase}"; return false; }
            if (Presence.Neutral) { why = "head neutral test"; return false; }
            if (s.Suspended) { why = "asleep"; return false; }
            if (s.Kneel != KneelPhase.Standing) { why = "kneeling"; return false; }   // the kneel owns body and arms
            if (s.HandsOnHead || s.HeadHands > 0f) { why = "hands on his head"; return false; }   // 0.16.0: the hands-up gestures need hands up
            if (s.Turning || s.TurnedAway) { why = "turned away"; return false; }
            if (s.WasHit) { why = "hit"; return false; }
            if (!s.ArmsUp || s.Progress < 1f) { why = "arms not fully up"; return false; }
            if (s.Moving) { why = "moving"; return false; }
            if (s.DropQueue.Count > 0 || s.ReportAt > 0f) { why = "dropping items on order"; return false; }
            if (bot.IsInPronePose || s.LyingDown) { why = "lying down"; return false; }
            if (bot.IsSprintEnabled) { why = "sprinting"; return false; }
            if (s.Gesture == GestureKind.Wiggle && (!Settings.Wiggle.Value || bot.PoseLevel < 0.85f)) { why = "wiggle off or not standing"; return false; }
            if (s.Gesture == GestureKind.Defiant && !Settings.Defiant.Value) { why = "turned off"; return false; }
            if (s.Gesture == GestureKind.Wave && !Settings.Wave.Value) { why = "turned off"; return false; }
            return true;
        }

        // A lean tips the head and shoulders about half a metre to the side; a wall there
        // would put them through it. Sphere casts both ways at shoulder and head height.
        private static bool Clear(Player bot, out string why)
        {
            Vector3 right = bot.Transform.Original.right; right.y = 0f;
            if (UMath.SqrMagnitude(right) < 1e-4f) { why = "no facing"; return false; }
            right.Normalize();
            float dist = Settings.WiggleClearance.Value * UMath.Clamp01(Settings.WiggleStrength.Value) + 0.15f;
            int mask = LayersMaskController.HighPolyWithTerrainMask;
            for (int i = 0; i < ClearHeights.Length; i++)
            {
                Vector3 from = UMath.Add(bot.Position, UMath.Mul(UMath.Vector3Up, ClearHeights[i]));
                if (Physics.SphereCast(from, 0.12f, right, out RaycastHit hit, dist, mask, QueryTriggerInteraction.Ignore))
                { why = $"wall {hit.distance:0.00} m to his right"; return false; }
                if (Physics.SphereCast(from, 0.12f, UMath.Neg(right), out hit, dist, mask, QueryTriggerInteraction.Ignore))
                { why = $"wall {hit.distance:0.00} m to his left"; return false; }
            }
            why = null;
            return true;
        }

        // Ends any gesture now. The lean eases back upright (SetTilt without force: the game's
        // own smoothing); a middle finger is stopped with the game's own reset
        // (AnimatedInteractions.ForceStopInteractions) and the left arm blends back. Nothing is
        // written to a dead or destroyed bot.
        internal static void Cancel(SurrenderState s, string why)
        {
            GestureKind had = s.Gesture;
            bool pending = s.WigglePendingUntil >= 0f || s.DefiantPendingUntil >= 0f || s.WavePendingUntil >= 0f;
            s.Gesture = GestureKind.None;
            s.WigglePendingUntil = -1f;
            s.DefiantPendingUntil = -1f;
            s.WavePendingUntil = -1f;
            if (had == GestureKind.None)
            {
                if (pending && Settings.VerboseLogs.Value) Log(s, $"pending gesture dropped ({why})");
                return;
            }
            Log(s, $"{(had == GestureKind.Wiggle ? "wiggle" : had == GestureKind.Wave ? "wave" : "middle finger")} interrupted ({why})");
            Player bot = s.Bot;
            if (s.Dead || bot == null || bot.MovementContext == null || !Perception.Alive(bot)) return;
            if (had == GestureKind.Wiggle) bot.MovementContext.SetTilt(0f);
            else if (had == GestureKind.Defiant)
            {
                IAnimatedInteractions ai = Interactions(bot);
                if (ai != null && ai.IsInteractionPlaying) ai.ForceStopInteractions();
            }
        }
    }
}
