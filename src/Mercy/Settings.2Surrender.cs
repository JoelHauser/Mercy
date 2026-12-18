using BepInEx.Configuration;
using UnityEngine;

namespace Mercy
{
    // F12 section "2. Surrender": when and how readily bots give up.
    // Bound in display order: common settings first, advanced ones (hidden until the menu's
    // Show advanced switch is on) after. Generated from one layout table in 0.28.0; edit here now.
    // Key names must never contain = \ " ' [ ] (BepInEx throws in Awake; scripts\pack.ps1 checks).
    // Renaming a key or moving it to another section needs a line in Settings.Layout.cs Moves.
    internal static partial class Settings
    {
        internal static ConfigEntry<float> ScavChance;
        internal static ConfigEntry<float> PmcChance;
        internal static ConfigEntry<float> BossChance;
        internal static Fixed<bool> LoneBossSurrender;
        internal static Fixed<float> LoneBossChance;
        internal static Fixed<float> BotSurrenderScale;
        internal static Fixed<int> RequiredFactors;
        internal static ConfigEntry<float> SurrenderCooldown;
        internal static ConfigEntry<bool> BoltWhenShot;
        internal static Fixed<float> HitGrace;
        internal static Fixed<bool> FastHolster;
        internal static Fixed<bool> FinishReloadInstantly;
        internal static Fixed<float> NerveMin;
        internal static Fixed<float> NerveMax;
        internal static Fixed<float> HighNerve;
        internal static Fixed<float> EvalInterval;
        internal static Fixed<float> PromptCheckDelay;
        internal static Fixed<float> SeenWithin;
        internal static Fixed<float> NerveResistance;
        internal static Fixed<float> CurveStart;
        internal static Fixed<float> ScavThreshold;
        internal static Fixed<float> ScavMax;
        internal static Fixed<float> PmcThreshold;
        internal static Fixed<float> PmcMax;
        internal static Fixed<float> BossThreshold;
        internal static Fixed<float> BossMax;
        internal static Fixed<float> PersonalityMin;
        internal static Fixed<float> PersonalityMax;
        internal static Fixed<float> ArmourConfidence;
        internal static Fixed<float> KitValueWeight;
        internal static Fixed<float> KitValueFull;
        internal static Fixed<float> ExperienceComposure;
        internal static Fixed<float> KitRecheck;
        internal static Fixed<float> InjuryThreshold;
        internal static Fixed<float> VitalThreshold;
        internal static Fixed<float> SevereInjury;
        internal static Fixed<float> SeverePressure;
        internal static Fixed<float> SevereChanceBoost;
        internal static Fixed<float> InjuryWeight;
        internal static Fixed<float> AmmoWeight;
        internal static Fixed<float> SuppressionWeight;
        internal static Fixed<float> SuppressionHalfLife;
        internal static Fixed<float> SustainedFireEvents;
        internal static Fixed<float> PinnedLevel;
        internal static Fixed<float> PinnedPressure;
        internal static Fixed<float> NearMissRadius;
        internal static Fixed<float> NearMissRange;
        internal static Fixed<float> OutnumberedWeight;
        internal static Fixed<float> OutnumberedRatio;
        internal static Fixed<float> EnemyMemory;
        internal static Fixed<float> SquadWeight;
        internal static Fixed<float> SquadMemory;
        internal static Fixed<float> AloneFactor;
        internal static Fixed<float> AllyRadius;
        internal static Fixed<float> AcknowledgeDistance;
        internal static Fixed<float> OfferMin;
        internal static Fixed<float> OfferMax;
        internal static Fixed<float> DropRetrySeconds;

        private static void BindSurrender(ConfigFile c)
        {
            ScavChance = c.Bind(S2, "Scav base chance", 0.35f,
                Range("How readily Scavs give up: at full pressure an average Scav surrenders about 1 check in 6. Scaled by pressure, nerve, personality, kit and experience.", 0f, 1f, false));
            PmcChance = c.Bind(S2, "PMC base chance", 0.12f,
                Range("How readily PMCs give up: about a third of a Scav's odds.", 0f, 1f, false));
            BossChance = c.Bind(S2, "Boss base chance", 0.03f,
                Range("Boss followers; only with Bosses can surrender on (section 1). Bosses themselves use the last survivor settings below.", 0f, 1f, false));
            // Boss last survivor can surrender: A boss never gives up while any of his guards may still be alive
            // (far away, asleep or despawned counts as alive). Once every guard is confirmed dead he may consider
            // it. A boss who spawned alone never does. Needs Bosses can surrender on (section 1).
            LoneBossSurrender = Fix(true);
            // Boss last survivor chance: Highest chance of a lone boss giving up, at full stress (badly hurt,
            // pinned down, out of ammo); nerve, personality and experience lower it. He weighs it at most 3 times
            // per raid, each time only if he is clearly worse off than when he last refused.
            LoneBossChance = Fix(0.3f);
            // Chance against bots: Multiplies the chance of giving up when the threat is a bot instead of you
            // (you: 1).
            BotSurrenderScale = Fix(0.85f);
            // Reasons needed: How many separate reasons must apply at once (injury, ammo, fire, being outnumbered,
            // losing his squad). Severe injury, being pinned down or a Stop demand count on their own.
            RequiredFactors = Fix(2);
            SurrenderCooldown = c.Bind(S2, "Cooldown after a surrender (s)", 30f,
                Range("Once he is fighting again, how long before he can give up again.", 0f, 300f, false));
            BoltWhenShot = c.Bind(S2, "Bolt when shot", true,
                Text("Hit while his hands are up, by anyone: he runs.", false));
            // Hits ignored after giving up (s): A man hit this soon after dropping his gun was shot by someone who
            // hadn't seen his hands go up yet: he stays down instead of bolting. Later hits still make him run.
            HitGrace = Fix(2f);
            // Fast weapon drop: Empties his hands with the game's quick holster before throwing the gun. Off: the
            // normal holster animation.
            FastHolster = Fix(true);
            // Cut a reload short: A reload in progress would hold up the drop. On: it is finished at once (as the
            // game does for bots) and the gun drops. Off: he finishes the reload first.
            FinishReloadInstantly = Fix(true);
            // Nerve min: Each bot rolls his nerve once per raid between min and max. High nerve: slower to give
            // up, quicker to try something.
            NerveMin = Fix(0f);
            // Nerve max: Upper end of the nerve roll.
            NerveMax = Fix(1f);
            // High nerve from: Bots at or above this nerve come back with only a knife if they find no gun.
            HighNerve = Fix(0.75f);
            // Check every (s): How often each bot in a fight weighs giving up (a hit or near miss brings the next
            // check forward).
            EvalInterval = Fix(3f);
            // Recheck after a hit (s): Being hit or shot at brings his next check forward to this soon (at most
            // every 0.8 s).
            PromptCheckDelay = Fix(0.25f);
            // Threat seen within (s): He only gives up to a threat he sees now, saw this recently, or is under
            // fire from while he knows of him.
            SeenWithin = Fix(3f);
            // Nerve resistance: How much nerve holds him back. 1: a bot with full nerve never gives up.
            NerveResistance = Fix(0.85f);
            // Chance starts at pressure: Below this pressure the chance is 0; it rises to the full base chance at
            // pressure 1.
            CurveStart = Fix(0.3f);
            // Scav pressure needed: Pressure a Scav needs (with enough reasons) before he rolls at all.
            ScavThreshold = Fix(0.4f);
            // Scav max chance: Cap on a Scav's chance per check, after everything.
            ScavMax = Fix(0.5f);
            // PMC pressure needed: Pressure a PMC needs before he rolls at all.
            PmcThreshold = Fix(0.5f);
            // PMC max chance: Cap on a PMC's chance per check.
            PmcMax = Fix(0.25f);
            // Boss pressure needed: Pressure a boss or follower needs before he rolls at all.
            BossThreshold = Fix(0.75f);
            // Boss max chance: Cap on a boss's or follower's chance per check.
            BossMax = Fix(0.08f);
            // Personality multiplier min: Applied to the bravest SAIN personalities.
            PersonalityMin = Fix(0.5f);
            // Personality multiplier max: Applied to Cowards.
            PersonalityMax = Fix(1.5f);
            // Armour confidence: How much class 6 armour dulls the fear of incoming fire and being outnumbered.
            // Never removes it.
            ArmourConfidence = Fix(0.3f);
            // Kit value weight: A man with expensive kit has more to lose: up to this much more willing to give
            // up.
            KitValueWeight = Fix(0.25f);
            // Kit value full at (roubles): Handbook value of everything he carries for the full kit value weight.
            KitValueFull = Fix(250000f);
            // Experience composure: Level and difficulty make him calmer: up to this much less likely to give up.
            // Never immune.
            ExperienceComposure = Fix(0.35f);
            // Re-value kit every (s): How often the value of a bot's kit is looked up again.
            KitRecheck = Fix(30f);
            // Hurt below (health): Health fraction where injury starts to count (a little at first, fully near
            // death).
            InjuryThreshold = Fix(0.6f);
            // Head or thorax below (health): Injury also counts a badly hurt head or thorax, a destroyed limb and
            // bleeding; the worst of these is used.
            VitalThreshold = Fix(0.6f);
            // Severe injury from: Injury this bad is a reason on its own (still a roll, still nerve and
            // personality).
            SevereInjury = Fix(0.6f);
            // Severe injury pressure floor: Pressure is at least this while he is severely injured.
            SeverePressure = Fix(0.6f);
            // Severe injury chance boost: Multiplies the chance per check while severely injured.
            SevereChanceBoost = Fix(2f);
            // Weight: injury: How much injury adds to pressure.
            InjuryWeight = Fix(0.45f);
            // Weight: out of ammo: No rounds left for his gun and none to reload, or no gun at all.
            AmmoWeight = Fix(0.35f);
            // Weight: suppression: Incoming fire: hits and shots passing close to him.
            SuppressionWeight = Fix(0.40f);
            // Suppression half-life (s): How fast the effect of incoming fire fades.
            SuppressionHalfLife = Fix(4f);
            // Full suppression at (shots): Recent shots at him for the full suppression weight. One stray shot
            // counts for little.
            SustainedFireEvents = Fix(6f);
            // Pinned down from: Suppression this heavy is a reason on its own, like severe injury. 1.1 turns it
            // off.
            PinnedLevel = Fix(0.8f);
            // Pinned down pressure floor: Pressure is at least this while he is pinned down.
            PinnedPressure = Fix(0.5f);
            // Near miss within (m): An enemy shot passing this close to him (nothing solid in between) counts as
            // fire at him; closer counts more.
            NearMissRadius = Fix(2f);
            // Near miss checked up to (m): Shots from farther away than this are not checked for near misses.
            NearMissRange = Fix(150f);
            // Weight: outnumbered: How much being outnumbered adds to pressure.
            OutnumberedWeight = Fix(0.25f);
            // Fully outnumbered at: Enemies per friendly (counting himself) for the full outnumbered weight.
            OutnumberedRatio = Fix(2f);
            // Enemy counts for (s): An enemy he saw this recently counts toward being outnumbered.
            EnemyMemory = Fix(10f);
            // Weight: squad: Squadmates killed recently, or his squad alive but none of them close.
            SquadWeight = Fix(0.30f);
            // Squad loss counts for (s): How long a dead squadmate weighs on him.
            SquadMemory = Fix(30f);
            // Squad too far away: Squad factor when his squad is alive but nobody is within the ally radius.
            AloneFactor = Fix(0.5f);
            // Allies within (m): Squadmates closer than this count as near him.
            AllyRadius = Fix(40f);
            // Acknowledged within (m): You take his surrender by coming this close in sight, aiming at him for a
            // moment, or giving an order. A bot takes it by taking custody.
            AcknowledgeDistance = Fix(25f);
            // Unanswered surrender min (s): Nobody has taken his surrender: he stays compliant this long (longer
            // while someone closes in), then looks after himself.
            OfferMin = Fix(15f);
            // Unanswered surrender max (s): Upper end of the unanswered wait.
            OfferMax = Fix(35f);
            // Drop retry after (s): If the game hasn't emptied his hands by then, the drop is checked and asked
            // again. After 3 tries he fights instead.
            DropRetrySeconds = Fix(1f);
        }
    }
}
