using BepInEx.Configuration;
using UnityEngine;

namespace Mercy
{
    // F12 section "6. Animations": poses, gestures, kneeling, head and turning.
    // Bound in display order: common settings first, advanced ones (hidden until the menu's
    // Show advanced switch is on) after. Generated from one layout table in 0.28.0; edit here now.
    // Key names must never contain = \ " ' [ ] (BepInEx throws in Awake; scripts\pack.ps1 checks).
    // Renaming a key or moving it to another section needs a line in Settings.Layout.cs Moves.
    internal static partial class Settings
    {
        internal static Fixed<bool> FaceCaptor;
        internal static ConfigEntry<float> Stance;
        internal static ConfigEntry<HandsStyle> HandsBehindHeadStyle;
        internal static Fixed<float> OpenHands;
        internal static ConfigEntry<bool> KneelVariants;
        internal static Fixed<bool> KneelBrace;
        internal static Fixed<bool> KneelReposition;
        internal static Fixed<bool> KneelFallbackCrouch;
        internal static Fixed<bool> TurnSteps;
        internal static ConfigEntry<bool> Wiggle;
        internal static ConfigEntry<bool> Defiant;
        internal static ConfigEntry<bool> Wave;   // 1.1.1 (Joel)
        internal static Fixed<bool> DemeanorEnabled;
        internal static ConfigEntry<bool> HeadMovement;
        internal static Fixed<bool> KneelIdle;
        internal static Fixed<bool> Flinch;
        internal static Fixed<float> UpperArmRaise;
        internal static Fixed<float> UpperArmForward;
        internal static Fixed<float> ForearmForward;
        internal static Fixed<float> ForearmInward;
        internal static Fixed<float> ArmUpright;
        internal static Fixed<float> ForearmTwist;
        internal static Fixed<float> PoseStrength;
        internal static Fixed<float> RaiseSeconds;
        internal static Fixed<float> LowerSeconds;
        internal static Fixed<float> EmergencyLowerSeconds;
        internal static Fixed<float> DrawLowerSeconds;
        internal static Fixed<float> TrembleDegrees;
        internal static Fixed<float> TrembleSpeed;
        internal static Fixed<float> FaceHysteresis;
        internal static Fixed<float> TurnSpeed;
        internal static Fixed<float> HandsOnHeadSeconds;
        internal static Fixed<float> HandsOnHeadDown;
        internal static Fixed<float> HandsOnHeadUp;
        internal static Fixed<float> HandsOnHeadYaw;
        internal static Fixed<float> WiggleChance;
        internal static Fixed<float> WiggleMaxChance;
        internal static Fixed<float> WiggleCooldown;
        internal static Fixed<float> WiggleStrength;
        internal static Fixed<int> WiggleSwings;
        internal static Fixed<float> WiggleSwingSeconds;
        internal static Fixed<float> WiggleDelayMin;
        internal static Fixed<float> WiggleDelayMax;
        internal static Fixed<float> WiggleWindow;
        internal static Fixed<float> WiggleSampleGap;
        internal static Fixed<float> WiggleClearance;
        internal static Fixed<float> DefiantChance;
        internal static Fixed<float> DefiantInfluence;
        internal static Fixed<float> DefiantMaxChance;
        internal static Fixed<float> DefiantCooldown;
        internal static Fixed<float> DefiantDelayMin;
        internal static Fixed<float> DefiantDelayMax;
        internal static Fixed<float> DefiantWindow;
        internal static Fixed<float> WaveChance, WaveMaxChance, WaveCooldown, WaveDelayMin, WaveDelayMax, WaveWindow;   // 1.1.1
        internal static Fixed<float> GestureBlend;
        internal static Fixed<float> DemeanorStrength;
        internal static Fixed<float> GlanceMin;
        internal static Fixed<float> GlanceMax;
        internal static Fixed<float> HeadMaxYaw;
        internal static Fixed<float> HeadMaxDown;
        internal static Fixed<float> HeadMaxUp;
        internal static Fixed<float> HeadSpeed;
        internal static Fixed<float> TorsoAssist;
        internal static Fixed<float> KneelHeadYaw;
        internal static Fixed<float> KneelTorsoYaw;
        internal static Fixed<float> KneelIdleStrength;
        internal static Fixed<float> FlinchStrength;
        internal static Fixed<float> FlinchCooldown;
        internal static Fixed<float> KneelDownSeconds;
        internal static Fixed<float> KneelFrightenedSeconds;
        internal static Fixed<float> KneelOneKneeSeconds;
        internal static Fixed<float> KneelWeightSteady;
        internal static Fixed<float> KneelWeightFrightened;
        internal static Fixed<float> KneelWeightOneKnee;
        internal static Fixed<float> KneelUpSeconds;
        internal static Fixed<float> KneelDefensiveSeconds;
        internal static Fixed<float> KneelQuickSeconds;
        internal static Fixed<float> KneelBraceChance;
        internal static Fixed<float> KneelStrength;
        internal static Fixed<float> KneelLean;
        internal static Fixed<float> KneelLeanScale;
        internal static Fixed<float> KneeHeight;
        internal static Fixed<float> KneelThighAngle;
        internal static Fixed<float> KneeSpread;
        internal static Fixed<float> KneelHipsForward;
        internal static Fixed<float> KneelSettledWeight;
        internal static Fixed<float> KneelTenseWeight;
        internal static Fixed<float> KneelSettledThigh;
        internal static Fixed<float> KneelTenseLean;
        internal static Fixed<float> KneelVariantHold;
        internal static Fixed<float> KneelMaxStep;
        internal static Fixed<float> KneelMaxSlope;
        internal static Fixed<float> KneelSpotRadius;
        internal static Fixed<float> HandsBehindHeadStrength;
        internal static Fixed<float> HandsBehindHead;
        internal static Fixed<float> HandsAboveNeck;
        internal static Fixed<float> ElbowsOut;
        internal static Fixed<float> HelmetExtra;

        private static void BindAnimations(ConfigFile c)
        {
            // Face the captor: Turns to face whoever holds him.
            FaceCaptor = Fix(true);
            Stance = c.Bind(S6, "Stance with hands up", 1f,
                Range("1 = standing, 0 = full crouch.", 0f, 1f, false));
            HandsBehindHeadStyle = c.Bind(S6, "Hands behind head", HandsStyle.Laced,
                Text("Laced: fingers interlaced. OneOverTheOther: one hand over the other. SideBySide: palms side by side, fingers meeting.", false));
            // Open hands: How far the fingers open while the hands are up. 0: the game's own gripping curl.
            OpenHands = Fix(1f);
            KneelVariants = c.Bind(S6, "Kneel variants", true,
                Text("Men kneel upright, settled back on their heels, or forward and tense, chosen from who they are and how they feel. Off: everyone kneels upright.", false));
            // Brace on the knee when rising: The front hand pushes on the front thigh while he rises over that
            // leg.
            KneelBrace = Fix(true);
            // Step to a spot with room: No room to kneel where he stands: he looks round for a spot that fits and
            // walks there with his hands up first.
            KneelReposition = Fix(true);
            // Crouch when kneeling is impossible: Where kneeling isn't possible: on, he crouches with his hands
            // up; off, he stays standing. Either way the reason is logged.
            KneelFallbackCrouch = Fix(false);
            // Turn with stepping feet: Big turns use the game's standing-turn animation (the feet step). Off:
            // always a pivot.
            TurnSteps = Fix(true);
            Wiggle = c.Bind(S6, "Wiggle", true,
                Text("Now and then a held bot leans left and right with his hands up (the friendly wiggle).", false));
            Defiant = c.Bind(S6, "Middle finger", true,
                Text("A held bot may flip you off once with his left hand while the right stays up. Only a gesture: no fight, no draw.", false));
            Wave = c.Bind(S6, "Wave", true,
                Text("A held bot may wave to his captor once with his left hand while the right stays up. His own choice: timid bots more often, bold ones rarely.", false));
            // Demeanor styles: Each held bot carries himself one of four ways (resigned, frightened, cautious,
            // defiant), shaping how he kneels, looks, fidgets and speaks. Never changes what he decides.
            DemeanorEnabled = Fix(true);
            HeadMovement = c.Bind(S6, "Head movement", true,
                Text("Held bots watch their captor and now and then glance at what they know about: their gun, where fire came from, a way out.", false));
            // Kneeling idle movement: While he kneels: an occasional small weight shift and settling of the
            // elbows.
            KneelIdle = Fix(true);
            // Flinch at near misses: A round passing close to a held bot's head makes him duck and hunch for half
            // a second.
            Flinch = Fix(true);
            // Arms: upper arm raise (deg): Elbow height: 0 = level with the shoulder, positive = above.
            UpperArmRaise = Fix(22f);
            // Arms: upper arm forward (deg): 0 = straight out to the side, 90 = straight ahead.
            UpperArmForward = Fix(20f);
            // Arms: forearm forward (deg): 0 = forearm straight up, positive tips the hands forward.
            ForearmForward = Fix(4f);
            // Arms: forearm inward (deg): Positive tips the hands in towards the head.
            ForearmInward = Fix(15f);
            // Arms: stay upright: How much raised arms keep to true vertical when his upper body leans. 0: they
            // lean with his chest; 1: fully upright.
            ArmUpright = Fix(0.8f);
            // Arms: forearm twist (deg): Turns the forearms about their length, to swing the palms forward.
            ForearmTwist = Fix(0f);
            // Arms: pose strength: Below 1 lets breathing and sway show through the arms.
            PoseStrength = Fix(1f);
            // Arms: raise time (s): How long the hands take to go up.
            RaiseSeconds = Fix(0.35f);
            // Arms: lower time (s): How long the hands take to come down.
            LowerSeconds = Fix(0.2f);
            // Arms: fast lower time (s): Shot, bolting, or scrambling for his gun.
            EmergencyLowerSeconds = Fix(0.08f);
            // Arms: draw lower time (s): When he goes for a gun or knife he kept, the arms come down this fast
            // while the draw starts.
            DrawLowerSeconds = Fix(0.22f);
            // Arms: tremble (deg): 0 turns it off.
            TrembleDegrees = Fix(0.8f);
            // Arms: tremble speed: How fast the tremble shakes.
            TrembleSpeed = Fix(6f);
            // Turn to you after (deg): He re-aims his face only once you have moved this far around him, so he
            // doesn't twitch with every step.
            FaceHysteresis = Fix(4f);
            // Turn speed (deg per s): How fast he turns on his feet.
            TurnSpeed = Fix(110f);
            // Hands on head: move time (s): Standing: how long the hands take from up to the back of his head, and
            // back.
            HandsOnHeadSeconds = Fix(0.9f);
            // Hands on head: head down max (deg): With his hands behind his head the neck can only bow a little;
            // replaces Head: down max meanwhile.
            HandsOnHeadDown = Fix(12f);
            // Hands on head: head up max (deg): Looking up with the hands on his head.
            HandsOnHeadUp = Fix(16f);
            // Hands on head: head turn max (deg): Standing with his hands on his head: the hands go round with the
            // head.
            HandsOnHeadYaw = Fix(50f);
            // Wiggle: chance: Per opportunity, before personality and nerve (cowards more, bold men less).
            // Opportunities: soon after he settles, and when you look back at him after an opening.
            WiggleChance = Fix(0.15f);
            // Wiggle: max chance: Cap on the final chance per opportunity.
            WiggleMaxChance = Fix(0.35f);
            // Wiggle: cooldown (s): Per bot, kept across recaptures.
            WiggleCooldown = Fix(90f);
            // Wiggle: strength: Fraction of a full lean.
            WiggleStrength = Fix(0.6f);
            // Wiggle: swings: Leans, alternating sides, then back to upright.
            WiggleSwings = Fix(4);
            // Wiggle: swing time (s): Per lean.
            WiggleSwingSeconds = Fix(0.3f);
            // Wiggle: after settling min (s): Delay after his arms are fully up before the first opportunity,
            // between min and max.
            WiggleDelayMin = Fix(0.8f);
            // Wiggle: after settling max (s): Upper end of that delay.
            WiggleDelayMax = Fix(2.5f);
            // Wiggle: window (s): A chosen wiggle waits at most this long for a suitable moment, else it is
            // skipped.
            WiggleWindow = Fix(4f);
            // Wiggle: sample gap (s): Least time between two wiggle rolls for one bot.
            WiggleSampleGap = Fix(20f);
            // Wiggle: clearance (m): Free space needed on both sides; a wall closer than this skips the wiggle.
            WiggleClearance = Fix(0.45f);
            // Middle finger: chance: Per surrender, rolled once after he settles, raised for bold personalities
            // and high nerve, lowered for timid ones.
            DefiantChance = Fix(0.05f);
            // Middle finger: personality influence: 0: every bot uses the plain chance; 1: full personality and
            // nerve bias.
            DefiantInfluence = Fix(1f);
            // Middle finger: max chance: Cap on the final per-surrender chance.
            DefiantMaxChance = Fix(0.15f);
            // Middle finger: cooldown (s): Per bot, kept across recaptures.
            DefiantCooldown = Fix(600f);
            // Middle finger: after settling min (s): When the roll happens after his arms are fully up, between
            // min and max.
            DefiantDelayMin = Fix(3f);
            // Middle finger: after settling max (s): Upper end of that delay.
            DefiantDelayMax = Fix(10f);
            // Middle finger: window (s): A chosen gesture waits at most this long for a suitable moment, else it
            // is skipped.
            DefiantWindow = Fix(8f);
            // 1.1.1 Wave: chance: Per surrender, rolled once after he settles (only when he didn't choose the
            // middle finger), raised for timid personalities, lowered for bold ones and a defiant demeanor.
            WaveChance = Fix(0.08f);
            // Wave: max chance: Cap on the final per-surrender chance.
            WaveMaxChance = Fix(0.2f);
            // Wave: cooldown (s): Per bot, kept across recaptures.
            WaveCooldown = Fix(600f);
            // Wave: after settling min / max (s): When the roll happens after his arms are fully up.
            WaveDelayMin = Fix(4f);
            WaveDelayMax = Fix(12f);
            // Wave: window (s): A chosen wave waits at most this long for a suitable moment, else it is skipped.
            WaveWindow = Fix(8f);
            // Gesture arm blend (s): How quickly the gesturing arm leaves and rejoins the hands-up pose.
            GestureBlend = Fix(0.15f);
            // Demeanor: strength: How different the styles look. 0: everyone neutral.
            DemeanorStrength = Fix(1f);
            // Head: glance every min (s): Time between glances, between min and max, scaled by demeanor.
            GlanceMin = Fix(3f);
            // Head: glance every max (s): Upper end of the glance interval.
            GlanceMax = Fix(9f);
            // Head: turn max (deg): Left/right from his body, standing.
            HeadMaxYaw = Fix(70f);
            // Head: down max (deg): How far he looks down.
            HeadMaxDown = Fix(35f);
            // Head: up max (deg): How far he looks up (at most 12 with his hands behind his head).
            HeadMaxUp = Fix(20f);
            // Head: speed (deg per s): Top speed of a head turn.
            HeadSpeed = Fix(200f);
            // Head: torso turn max (deg): Standing: a look far to the side turns his upper back by up to this
            // much; never his hips.
            TorsoAssist = Fix(15f);
            // Head: kneeling turn max (deg): Kneeling with his hands behind his head: how far the head turns from
            // his chest.
            KneelHeadYaw = Fix(55f);
            // Head: kneeling torso turn max (deg): Kneeling: how far his upper back may turn from his hips to help
            // a look.
            KneelTorsoYaw = Fix(12f);
            // Kneeling idle strength: How big the kneeling idle movements are.
            KneelIdleStrength = Fix(1f);
            // Flinch: strength: How big the flinch is.
            FlinchStrength = Fix(1f);
            // Flinch: cooldown (s): Automatic fire can't restart it faster than this; each flinch leaves the next
            // weaker for a while.
            FlinchCooldown = Fix(0.7f);
            // Kneel: steady time (s): Steady descent: one foot back, a knee down, the other beside it.
            KneelDownSeconds = Fix(2.3f);
            // Kneel: frightened time (s): Frightened descent: both knees down nearly together, hunched.
            KneelFrightenedSeconds = Fix(1.3f);
            // Kneel: one knee first time (s): Down on one knee, a pause, then the other.
            KneelOneKneeSeconds = Fix(2.8f);
            // Kneel: steady weight: Relative chance of each descent before personality, nerve, wounds and kit
            // adjust it. 0 turns a style off.
            KneelWeightSteady = Fix(1f);
            // Kneel: frightened weight: Relative chance of the frightened descent.
            KneelWeightFrightened = Fix(1f);
            // Kneel: one knee first weight: Relative chance of the one-knee-first descent.
            KneelWeightOneKnee = Fix(0.8f);
            // Kneel: stand up time (s): Compliant rise (ordered up, let go).
            KneelUpSeconds = Fix(1.7f);
            // Kneel: defensive stand time (s): Prompt, guarded rise when he draws or reacts to danger.
            KneelDefensiveSeconds = Fix(0.9f);
            // Kneel: quick stand time (s): Escape rise (bolting, scrambling, shot): his fastest. Wounds and heavy
            // kit slow every rise.
            KneelQuickSeconds = Fix(0.7f);
            // Kneel: brace chance: For a compliant rise; more for an escape and when wounded, less while drawing.
            KneelBraceChance = Fix(0.55f);
            // Kneel: leg pose strength: 1: full kneel. Lower blends towards the game's crouch (for tuning).
            KneelStrength = Fix(1f);
            // Kneel: torso lean (deg): Forward lean of the back while kneeling.
            KneelLean = Fix(4f);
            // Kneel: transition lean scale: Scales each style's forward lean in the middle of a transition.
            KneelLeanScale = Fix(1f);
            // Kneel: knee height (m): Knee joint above the ground. Raise if knees sink, lower if they float.
            KneeHeight = Fix(0.09f);
            // Kneel: thigh angle (deg): Thighs forward of vertical; more puts the knees further ahead of the hips.
            KneelThighAngle = Fix(8f);
            // Kneel: knee spread (m): Knees this much wider than the hips, each side.
            KneeSpread = Fix(0.04f);
            // Kneel: hips forward (m): Hips ahead (+) or behind (-) of where he stands.
            KneelHipsForward = Fix(0f);
            // Kneel: settled weight: How often men settle back over their heels (upright = 1). 0: never.
            KneelSettledWeight = Fix(1f);
            // Kneel: tense weight: How often men kneel forward and tense (upright = 1). 0: never.
            KneelTenseWeight = Fix(1f);
            // Kneel: settled thigh angle (deg): Thighs forward of vertical when settled back.
            KneelSettledThigh = Fix(46f);
            // Kneel: tense forward lean (deg): Extra forward lean of the tense kneel.
            KneelTenseLean = Fix(10f);
            // Kneel: keep a variant at least (s): A man changes how he kneels at most this often, and only on a
            // real change of mood.
            KneelVariantHold = Fix(20f);
            // Kneel: max ground step (m): Ground under each knee and foot must be within this of where he stands,
            // or he doesn't kneel.
            KneelMaxStep = Fix(0.12f);
            // Kneel: max slope (deg): Steeper ground under a knee or foot: he doesn't kneel.
            KneelMaxSlope = Fix(20f);
            // Kneel: room search radius (m): How far from where he stands a spot with room is looked for.
            KneelSpotRadius = Fix(2f);
            // Hands behind head: strength: 0 keeps the hands-up arms while kneeling.
            HandsBehindHeadStrength = Fix(1f);
            // Hands behind head: distance (m): How far behind the head the palms rest.
            HandsBehindHead = Fix(0.11f);
            // Hands behind head: height (m): Palms this far above the top of the neck.
            HandsAboveNeck = Fix(0.08f);
            // Hands behind head: elbows out: How far the elbows point out to the sides.
            ElbowsOut = Fix(1f);
            // Hands behind head: helmet extra (m): Hands kept this much further from the head when he wears a
            // helmet.
            HelmetExtra = Fix(0.035f);
        }
    }
}
