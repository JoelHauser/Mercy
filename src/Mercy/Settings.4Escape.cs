using BepInEx.Configuration;
using UnityEngine;

namespace Mercy
{
    // F12 section "4. Prisoner escape and recovery": openings, escape, recovery, hand-back to the AI.
    // Bound in display order: common settings first, advanced ones (hidden until the menu's
    // Show advanced switch is on) after. Generated from one layout table in 0.28.0; edit here now.
    // Key names must never contain = \ " ' [ ] (BepInEx throws in Awake; scripts\pack.ps1 checks).
    // Renaming a key or moving it to another section needs a line in Settings.Layout.cs Moves.
    internal static partial class Settings
    {
        internal static Fixed<bool> PrisonerNoticesAbandon;
        internal static Fixed<float> IgnoredRecoverRange;
        internal static ConfigEntry<bool> RecoverOwnWeapon;
        internal static ConfigEntry<bool> ScavengeWeapons;
        internal static ConfigEntry<bool> HighNerveKnife;
        internal static ConfigEntry<float> BreakChance;
        internal static ConfigEntry<bool> FireBreaks;
        internal static Fixed<bool> DefendWhenFleeing;
        internal static Fixed<bool> QuickHandBack;
        internal static Fixed<bool> LocalReactions;
        internal static Fixed<float> OpeningDelay;
        internal static Fixed<float> BreakInterval;
        internal static Fixed<float> OpportunityBoost;
        internal static Fixed<float> SquadBoost;
        internal static Fixed<float> KnifeRange;
        internal static Fixed<float> SidearmRange;
        internal static Fixed<float> ScrambleRange;
        internal static Fixed<float> ExposureDistance;
        internal static Fixed<float> EscapeMinDistance;
        internal static Fixed<float> DrawWeight;
        internal static Fixed<float> KnifeWeight;
        internal static Fixed<float> ScrambleWeight;
        internal static Fixed<float> EscapeWeight;
        internal static Fixed<float> HideWeight;
        internal static Fixed<float> ScrambleTimeout;
        internal static Fixed<float> ScrambleCooldown;
        internal static Fixed<float> ReactionMin;
        internal static Fixed<float> ReactionMax;
        internal static Fixed<float> IntimidationSeconds;
        internal static Fixed<float> OrderCompliance;
        internal static Fixed<float> ApproachStep;
        internal static Fixed<bool> Quickdraw;
        internal static Fixed<float> DrawHandoffTimeout;
        internal static Fixed<float> DrawRetrySeconds;
        internal static Fixed<float> WatchAngle;
        internal static Fixed<float> LeaveDistance;
        internal static Fixed<float> WalkAwayMargin;
        internal static Fixed<float> LeaveSeconds;
        internal static Fixed<float> AbandonAssessMin;
        internal static Fixed<float> AbandonAssessMax;
        internal static Fixed<float> WitnessRadius;
        internal static Fixed<float> WitnessEscape;
        internal static Fixed<float> FleeDistance;
        internal static Fixed<float> RetreatDistance;
        internal static Fixed<float> RetreatTimeout;
        internal static Fixed<float> ArrivalTolerance;
        internal static Fixed<float> Grace;
        internal static Fixed<float> ResurrenderDistance;
        internal static Fixed<float> AimTolerance;
        internal static Fixed<float> AimConfirm;
        internal static Fixed<float> RecaptureResistance;
        internal static Fixed<float> FleeCommit;
        internal static Fixed<float> EscapeMemory;
        internal static Fixed<float> KeepAwayRadius;
        internal static Fixed<int> KeepAwayLegs;
        internal static Fixed<float> HeadingLookAhead;
        internal static Fixed<float> QuickHandBackDistance;
        internal static Fixed<float> QuickHandBackSeconds;
        internal static Fixed<float> AvoidRadius;
        internal static ConfigEntry<bool> OwnGunWhenUnseen;
        internal static Fixed<float> ScavengeRadius;
        internal static Fixed<float> ScavengeAvoid;
        internal static Fixed<float> RecoveryTimeout;
        internal static Fixed<float> PickupRange;
        internal static Fixed<float> PickupTimeout;
        internal static Fixed<float> FireBreakNearMiss;
        internal static Fixed<float> FireBreakQuiet;
        internal static Fixed<float> FireRecoverRange;
        internal static Fixed<float> FireCoverRadius;
        internal static Fixed<float> FireCoverSeconds;
        internal static Fixed<float> CoverRadius;
        internal static Fixed<int> PathCandidates;
        internal static Fixed<int> PathRetries;
        internal static Fixed<float> StallSeconds;
        internal static Fixed<float> ProgressMeters;

        private static void BindEscape(ConfigFile c)
        {
            // Notices being left: A held man whose bot captor walks away, and whom nobody else covers, notices it,
            // lowers his hands and leaves or goes for a gun. Off: he reacts as if his captor vanished (run, hide
            // or draw).
            PrisonerNoticesAbandon = Fix(true);
            // Fetch his gun after being ignored (m): Ignored by the bot he gave up to, a man walks back for his
            // dropped gun if it lies within this walking distance, is reachable and nobody has him covered;
            // otherwise he moves to safety. 0: never.
            IgnoredRecoverRange = Fix(15f);
            RecoverOwnWeapon = c.Bind(S4, "Go back for his own gun", true,
                Text("After getting away, he returns for his dropped gun if it is still there and you weren't near it.", false));
            ScavengeWeapons = c.Bind(S4, "Look for another gun", true,
                Text("After getting away unarmed, he may go for a loose gun or one on a body nearby.", false));
            HighNerveKnife = c.Bind(S4, "Fight with a knife", true,
                Text("High-nerve bots with no gun to find come back with their knife.", false));
            BreakChance = c.Bind(S4, "Break chance", 0.15f,
                Range("When you give him an opening (look away, reload, step out of sight): the chance each time he weighs it that he acts. Scaled by his nerve.", 0f, 1f, false));
            FireBreaks = c.Bind(S4, "Incoming fire breaks a hold-up", true,
                Text("A hit or near miss on a prisoner or his bot captor from anyone outside the hold-up ends it: the captor fights, the prisoner gets to safety. A human captor keeps control.", false));
            // Fight back when fleeing: A man getting away who comes under fire and carries a usable gun may draw
            // it instead of running for cover. Off: cover only.
            DefendWhenFleeing = Fix(true);
            // Quick hand-back to his own AI: A man let go or left behind is handed to his own AI (SAIN, ORBIT, the
            // game) as soon as he is on his feet and on his way. Off: he flees in legs and regroups first.
            QuickHandBack = Fix(true);
            // Runs when another prisoner is shot: A held bot who sees another one shot runs.
            LocalReactions = Fix(true);
            // Opening: must last (s): For gradual openings (you look away, he loses sight of you) he waits this
            // long on top of his reaction time. Clear ones (reloading, inventory, gun away) only take his reaction
            // time.
            OpeningDelay = Fix(1.5f);
            // Opening: roll every (s): While an opening lasts he reassesses this often (varied a little each
            // time).
            BreakInterval = Fix(1f);
            // Opening: gun nearby boost: His own gun close, reachable and away from you multiplies the break
            // chance by up to 1 + this.
            OpportunityBoost = Fix(2f);
            // Opening: squad nearby boost: Free squadmates close by make him up to 1 + this more likely to act on
            // an opening.
            SquadBoost = Fix(0.5f);
            // Opening: knife range (m): Closer than this a knife is an option.
            KnifeRange = Fix(4f);
            // Opening: draw range (m): Closer than this drawing a gun he still carries is an option.
            SidearmRange = Fix(30f);
            // Opening: scramble range (m): His dropped gun within this distance (and reachable) is an option: he
            // runs for it.
            ScrambleRange = Fix(10f);
            // Opening: gun safe from you beyond (m): The closer you stand to his dropped gun, the less he wants to
            // go for it.
            ExposureDistance = Fix(8f);
            // Opening: run only beyond (m): Closer than this, running isn't an option.
            EscapeMinDistance = Fix(6f);
            // Opening: draw weight: How the options compare; each is scaled by nerve, personality and the
            // situation.
            DrawWeight = Fix(1f);
            // Opening: knife weight: Relative weight of a knife attack.
            KnifeWeight = Fix(0.8f);
            // Opening: scramble weight: Relative weight of running for his dropped gun.
            ScrambleWeight = Fix(1.6f);
            // Opening: run weight: Relative weight of running away.
            EscapeWeight = Fix(0.5f);
            // Opening: slip into cover weight: Ducking out of sight nearby instead of running far. Likelier for
            // low nerve, cautious men and bad legs.
            HideWeight = Fix(0.6f);
            // Opening: scramble time limit (s): A run for his gun gives up after this long.
            ScrambleTimeout = Fix(8f);
            // Opening: no second scramble for (s): After a scramble is stopped, so he doesn't flip back and forth.
            ScrambleCooldown = Fix(15f);
            // Reaction time min (s): Each bot rolls his reaction time once per raid between min and max. What he
            // sees reaches his decisions only after it (quicker with high nerve, slower when hurt).
            ReactionMin = Fix(0.35f);
            // Reaction time max (s): Upper end of the reaction time roll.
            ReactionMax = Fix(0.9f);
            // Warning shot holds him (s): A shot from you that passes close (not a hit) keeps him still this long,
            // scaled by nerve.
            IntimidationSeconds = Fix(6f);
            // Order holds him (s): A fresh order holds him to it this long before he looks for an opening again.
            OrderCompliance = Fix(3f);
            // Coming closer counts after (m): You closing this much distance (within 8 m) is noticed and may get a
            // reaction.
            ApproachStep = Fix(2f);
            // Quickdraw sidearm: A sidearm drawn when he resists uses the game's fast pistol draw. Primaries
            // always use their normal draw.
            Quickdraw = Fix(true);
            // Draw hand-off limit (s): While he draws, the mod keeps him (facing you, not firing) until the weapon
            // is ready, at most this long, then hands him to his AI.
            DrawHandoffTimeout = Fix(3f);
            // Retry a refused draw (s): A draw the game refuses (hands still busy) is tried again for this long
            // without a new decision.
            DrawRetrySeconds = Fix(1.5f);
            // Covered within (deg): Your aim further off him than this counts as an opening. So do reloading, the
            // inventory, no gun in hand and no line of sight.
            WatchAngle = Fix(30f);
            // Captor gone beyond (m): The captor counts as walking away when farther than this AND farther than
            // his closest approach plus the margin below.
            LeaveDistance = Fix(25f);
            // Captor walks away by (m): How much farther than his closest approach the captor must go before it
            // counts as leaving.
            WalkAwayMargin = Fix(12f);
            // Captor out of sight for (s): He can't see his captor this long: he treats him as gone.
            LeaveSeconds = Fix(6f);
            // Left: reaction min (s): Once it is clear his captor has left him, this long before he acts (scaled
            // by nerve and personality, at most 2.5 s).
            AbandonAssessMin = Fix(0.3f);
            // Left: reaction max (s): Upper end of that reaction.
            AbandonAssessMax = Fix(1.2f);
            // Sees a prisoner shot within (m): How close another held bot must be to react to a prisoner being
            // shot.
            WitnessRadius = Fix(40f);
            // Runs when he sees it chance: Chance he runs when he sees it.
            WitnessEscape = Fix(1f);
            // Flee distance from captivity (m): A man fleeing or let go keeps going, leg by leg through cover,
            // until he is this far from where he was held and from the threat he last saw, and out of its sight.
            FleeDistance = Fix(40f);
            // Retreat distance (m): How far a single retreat leg aims to take him.
            RetreatDistance = Fix(35f);
            // Retreat time limit (s): A retreat leg ends after this long wherever he is.
            RetreatTimeout = Fix(15f);
            // Arrived within (m): How close to a destination counts as there.
            ArrivalTolerance = Fix(2f);
            // Grace after running (s): After he starts running, how long before he can be caught again.
            Grace = Fix(4f);
            // Catch: within (m): Aiming at a running man this close makes him give up again.
            ResurrenderDistance = Fix(12f);
            // Catch: aim within (deg): How directly you must aim at him to catch him again.
            AimTolerance = Fix(10f);
            // Catch: aim for (s): How long you must hold that aim.
            AimConfirm = Fix(0.4f);
            // Catch: resist chance: Times nerve: with a gun still on him, the chance he draws instead of giving up
            // again.
            RecaptureResistance = Fix(0.5f);
            // No going back for a gun (s): Once he has fled, a gun lying where he was held is left alone this
            // long; guns elsewhere stay options.
            FleeCommit = Fix(60f);
            // Remembers the capture (s): After his release a man remembers where he was held and the threat he
            // last saw for this long; unarmed, he doesn't drift back there.
            EscapeMemory = Fix(150f);
            // Keep away radius (m): Within that memory, an unarmed ex-prisoner whose own AI walks him back this
            // close to the capture spot is taken away again for one leg.
            KeepAwayRadius = Fix(25f);
            // Keep away legs at most: How many times per release he is steered away again.
            KeepAwayLegs = Fix(3);
            // Allow for the captor walking (s): Escape routes are judged against where a walking captor will be in
            // this many seconds, so he doesn't leave the same way. 0: only the captor's position.
            HeadingLookAhead = Fix(6f);
            // Hand back after (m): With quick hand-back on: handed to his own AI once this far from where he was
            // held (or sooner once out of sight and 4 m away).
            QuickHandBackDistance = Fix(8f);
            // Hand back within (s): With quick hand-back on: his own AI has him after this long on his way,
            // whatever the distance.
            QuickHandBackSeconds = Fix(5f);
            // Own gun: keep away from you (m): He only goes back for his gun if you are at least this far from it.
            AvoidRadius = Fix(20f);
            OwnGunWhenUnseen = c.Bind(S4, "Own gun: may go back when you are out of sight", true,
                Text("A man you left or let go (not one who escaped) chooses, the moment you're out of his sight, whether to go back for his own gun: braver men more often. Never while you can see him or the gun. Off: he never goes near where he last saw you.", false));
            // Other guns: search radius (m): How far he looks for another gun.
            ScavengeRadius = Fix(60f);
            // Other guns: keep away from you (m): He only goes for another gun if you are at least this far from
            // it.
            ScavengeAvoid = Fix(20f);
            // Give up walking after (s): A walk to a gun is abandoned after this long.
            RecoveryTimeout = Fix(30f);
            // Pick-up range (m): How close he must be to pick a gun up.
            PickupRange = Fix(1.5f);
            // Pick-up time limit (s): A pick-up that hasn't finished by then is given up.
            PickupTimeout = Fix(5f);
            // Fire: near miss within (m): How close a round must pass the prisoner or his captor to count as fire
            // at them.
            FireBreakNearMiss = Fix(1.5f);
            // Fire: no new surrender for (s): After a hold-up is broken by fire, neither man can give up or take a
            // prisoner again until this long after the last round near him.
            FireBreakQuiet = Fix(8f);
            // Fire: go for his gun within (m): Under fire, a prisoner only dashes for his own dropped gun this
            // close to it; otherwise he goes for cover. 0: never.
            FireRecoverRange = Fix(6f);
            // Fire: cover within (m): How far a prisoner looks for a spot hidden from the fire.
            FireCoverRadius = Fix(15f);
            // Fire: move to cover at most (s): A move to cover ends after this long wherever he is, and his own AI
            // has him from there.
            FireCoverSeconds = Fix(8f);
            // Hiding: cover search radius (m): How far he looks for a hidden spot when he slips away.
            CoverRadius = Fix(20f);
            // Movement: points tried: Candidate spots per retreat or cover search.
            PathCandidates = Fix(12);
            // Movement: retries when stuck: New routes tried when he gets stuck.
            PathRetries = Fix(3);
            // Movement: stuck after (s): Without making progress for this long he counts as stuck.
            StallSeconds = Fix(3f);
            // Movement: progress (m): Movement that counts as progress.
            ProgressMeters = Fix(0.5f);
        }
    }
}
