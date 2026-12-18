using BepInEx.Configuration;
using UnityEngine;

namespace Mercy
{
    // F12 section "3. Captors and squads": bots taking, sparing or ignoring prisoners; squads; endings.
    // Bound in display order: common settings first, advanced ones (hidden until the menu's
    // Show advanced switch is on) after. Generated from one layout table in 0.28.0; edit here now.
    // Key names must never contain = \ " ' [ ] (BepInEx throws in Awake; scripts\pack.ps1 checks).
    // Renaming a key or moving it to another section needs a line in Settings.Layout.cs Moves.
    internal static partial class Settings
    {
        internal static ConfigEntry<float> AcceptChance;
        internal static ConfigEntry<float> SpareChance;
        internal static ConfigEntry<bool> IgnoreSurrender;
        internal static ConfigEntry<float> IgnoreChance;
        internal static Fixed<float> IgnoreInfluence;
        internal static Fixed<float> IgnoreTruceSeconds;
        internal static ConfigEntry<int> MaxAiEncounters;
        internal static Fixed<float> HoldMin;
        internal static Fixed<float> HoldMax;
        internal static ConfigEntry<bool> AlliedCaptors;
        internal static Fixed<bool> NaturalEndings;
        internal static Fixed<bool> GuardStaysBehind;
        internal static ConfigEntry<bool> CaptorLooting;
        internal static ConfigEntry<bool> GearDemands;
        internal static Fixed<float> CaptorKneelChance;
        internal static Fixed<float> CaptorHandsOnHeadChance;
        internal static Fixed<float> CaptorTurnChance;
        internal static Fixed<float> CaptorCloseChance;
        internal static ConfigEntry<float> LethalIntent;
        internal static ConfigEntry<float> BoltLethal;
        internal static Fixed<bool> SquadRestraint;
        internal static Fixed<bool> ObserverRestraint;
        internal static ConfigEntry<bool> SquadCover;
        internal static ConfigEntry<bool> CaptorAim;
        internal static Fixed<float> CaptorAimLow;
        internal static Fixed<float> CaptorAimHigh;
        internal static Fixed<float> CaptorAimAlways;
        internal static Fixed<float> AcceptRange;
        internal static Fixed<float> CaptorApproachFrom;
        internal static Fixed<float> CaptorGuardDistance;
        internal static Fixed<float> CaptorApproachSpeed;
        internal static Fixed<float> CaptorStandoff;
        internal static Fixed<float> OrderGapMin;
        internal static Fixed<float> OrderGapMax;
        internal static Fixed<float> AiOrderRange;
        internal static Fixed<float> BusyRelease;
        internal static Fixed<float> QuietBeforeGuarding;
        internal static Fixed<float> MinEngageSeconds;
        internal static Fixed<bool> CaptorGlances;
        internal static Fixed<float> LingerMin;
        internal static Fixed<float> LingerMax;
        internal static Fixed<float> WalkAwayChance;
        internal static Fixed<float> NoRecaptureSeconds;
        internal static Fixed<float> LootChance;
        internal static Fixed<float> LootMinValue;
        internal static Fixed<int> LootMaxItems;
        internal static Fixed<float> LootRisk;
        internal static Fixed<bool> CollectDemanded;
        internal static Fixed<float> DemandedRisk;
        internal static Fixed<float> MeleePickupChance;
        internal static Fixed<bool> LootAfterRelease;
        internal static Fixed<float> LootTimeLimit;
        internal static Fixed<bool> LootStandBeside;
        internal static Fixed<float> LootNearDistance;
        internal static Fixed<float> LootMaxDistance;
        internal static Fixed<float> LootDistanceWeight;
        internal static Fixed<float> LootReweighSeconds;
        internal static Fixed<int> LootMaxPostpone;
        internal static Fixed<float> LootSightRange;
        internal static Fixed<float> LootSearchSeconds;
        internal static Fixed<float> RivalWeight;
        internal static Fixed<float> ViolenceWeight;
        internal static Fixed<float> ViolenceMemory;
        internal static Fixed<float> IncompleteWeight;
        internal static Fixed<float> RefusalLethal;
        internal static Fixed<float> ExecuteMax;
        internal static Fixed<float> SquadNoticeRadius;
        internal static Fixed<float> SquadRejectChance;
        internal static Fixed<float> WatchSeconds;
        internal static Fixed<float> ObserverRadius;
        internal static Fixed<float> ObserverRespect;
        internal static Fixed<float> FleeingRespect;
        internal static Fixed<float> RestraintMemory;
        internal static Fixed<float> ExPrisonerHoldFire;
        internal static Fixed<float> GuardDistance;
        internal static Fixed<float> CoverWait;
        internal static Fixed<float> GuardReaction;
        internal static Fixed<bool> GuardScans;
        internal static Fixed<float> GuardGiveUp;

        private static void BindCaptors(ConfigFile c)
        {
            AcceptChance = c.Bind(S3, "Take prisoner chance", 0.65f,
                Range("When guarding him is practical (gun with rounds, not under fire, no other threat in sight, prisoner in sight and close): the chance the bot takes custody, before personality.", 0f, 1f, false));
            SpareChance = c.Bind(S3, "Spare chance", 0.75f,
                Range("Not taking custody: the chance he still holds his fire instead of fighting on. Being unable to guard a man never by itself means killing him.", 0f, 1f, false));
            IgnoreSurrender = c.Bind(S3, "Ignore surrenders", true,
                Text("A bot may decide a man giving up to him isn't worth his time: no custody, no orders, no walk over for gear, no fight. He holds fire and goes on with his raid. The man soon notices, lowers his hands, takes his gun back if he safely can (or moves to safety), and the two leave each other be for a while. Other bots still guarding the man keep him covered.", false));
            IgnoreChance = c.Bind(S3, "Ignore chance", 0.2f,
                Range("Base chance a bot ignores a surrender, rolled once before he decides anything else.", 0f, 1f, false));
            // Ignore: personality and situation: 0: every bot uses the plain ignore chance. 1: full influence.
            // Bold or timid bots, a bot busy with another threat, far away or unable to guard ignore more; careful
            // ones, looters, rivals and men with valuable kit get more attention. Never a man who hurt him.
            IgnoreInfluence = Fix(1f);
            // Truce after an ignored surrender (s): After an ignored surrender the man and that bot (and the
            // squadmates who held fire) don't fire at each other for this long, armed or not, so a target left
            // over from the fight can't start a firefight. Ends at once if either hits the other. 0: no truce.
            IgnoreTruceSeconds = Fix(30f);
            MaxAiEncounters = c.Bind(S3, "Bot-held prisoners at once", 4,
                IntRange("Across the map. Further surrenders to bots are spared or refused instead of taken.", 0, 16, false));
            // Hold time min (s): How long a bot keeps a prisoner before letting him go (or earlier, by his plan).
            // Never indefinite.
            HoldMin = Fix(25f);
            // Hold time max (s): Upper end of the hold time.
            HoldMax = Fix(70f);
            AlliedCaptors = c.Bind(S3, "Your allies make bots surrender", true,
                Text("Bots on your side can make a bot give up and hold fire, but never guard him themselves; you can take over their prisoner with the order menu.", false));
            // Captors end encounters on their own: Once done with a prisoner (disarmed, gear taken), a bot decides
            // what next: tell him to go, walk away, or leave a squadmate to watch him. Off: every encounter waits
            // for the hold time and ends with a Leave order.
            NaturalEndings = Fix(true);
            // Squadmate may stay behind: A captor walking away may hand his prisoner to the squadmate covering
            // him; the squad moves on and the guard follows a little later.
            GuardStaysBehind = Fix(true);
            CaptorLooting = c.Bind(S3, "Captors take dropped gear", true,
                Text("A bot captor weighs what his prisoner dropped (value, gaps in his own kit, room, safety, his nature) and may take some, all or nothing. Real inventory moves only.", false));
            GearDemands = c.Bind(S3, "Captors demand gear", true,
                Text("A captor without body armour, a rig or a backpack may order his prisoner to drop one that fits him and is worth having, then picks it up.", false));
            // Kneel order chance: Chance a captor's plan orders his prisoner onto his knees (needs Kneel on Get
            // down, section 5).
            CaptorKneelChance = Fix(0.4f);
            // Hands on head order chance: Chance a captor's plan includes Hands on head once the prisoner is
            // disarmed.
            CaptorHandsOnHeadChance = Fix(0.35f);
            // Turn around order chance: Chance a captor's plan includes Turn around (before he takes the
            // prisoner's gear, or to keep him looking away).
            CaptorTurnChance = Fix(0.3f);
            // Close in chance: Chance (once per custody) a captor walks closer to a disarmed prisoner to give
            // orders and control him. Only with nothing threatening him; stops on any threat.
            CaptorCloseChance = Fix(0.55f);
            LethalIntent = c.Bind(S3, "Lethal intent chance", 0.25f,
                Range("Base chance, decided once when a bot takes custody, that he means to shoot the man when he is done with him, even if he complies. More for aggressive personalities and rivals, less for timid ones.", 0f, 1f, false));
            BoltLethal = c.Bind(S3, "Fire at a runner chance", 0.3f,
                Range("Base chance a captor opens fire on a prisoner who runs from custody unarmed instead of letting him go. A man going for a weapon is always fought.", 0f, 1f, false));
            // Squad holds fire: When a bot takes, spares or ignores a prisoner, his nearby squadmates hold their
            // fire at that man too. Every other enemy is fought as normal.
            SquadRestraint = Fix(true);
            // Other bots may spare him: Bots outside the captor's squad who see a man with his hands up decide for
            // themselves: hold fire, ignore him for another threat, let him leave, or fight.
            ObserverRestraint = Fix(true);
            SquadCover = c.Bind(S3, "Squadmate covers the captor", true,
                Text("One free squadmate takes a spot to the side and covers the prisoner while the captor works. Never one of your allies.", false));
            CaptorAim = c.Bind(S3, "Captors keep their gun on the prisoner", true,
                Text("A bot captor raises his sights onto his prisoner and keeps them there longer the more dangerous he judges him (close, moving, armed, hands coming down), lowering to the ready in between. Off: he only watches him.", false));
            // Captor aim: time raised at low threat (s): How long a captor keeps his sights up on a prisoner he
            // sees as little danger, before lowering to the ready.
            CaptorAimLow = Fix(3f);
            // Captor aim: time raised at high threat (s): How long he keeps them up on a prisoner he sees as
            // dangerous.
            CaptorAimHigh = Fix(20f);
            // Captor aim: always raised from threat: From this threat (0 to 1) up, the sights never come down. 1:
            // never always raised.
            CaptorAimAlways = Fix(0.75f);
            // Guard range (m): Farther than this a bot won't take custody unless he can walk up to the man. The
            // surrender itself can happen at any range.
            AcceptRange = Fix(20f);
            // Walk up from (m): A captor farther than his order range walks up along a complete path, only while
            // nothing threatens him. 0: never walks up.
            CaptorApproachFrom = Fix(60f);
            // Guard distance (m): Where a captor who walks up stops (closer only if he lost sight of the
            // prisoner).
            CaptorGuardDistance = Fix(8f);
            // Walk-up speed: Fraction of his walking speed (never a sprint).
            CaptorApproachSpeed = Fix(0.8f);
            // Close-in distance (m): Where a captor who closes in stops: out of arm's reach, never on the dropped
            // gun.
            CaptorStandoff = Fix(3.5f);
            // Between orders min (s): Time between a bot captor's orders, between min and max.
            OrderGapMin = Fix(2.5f);
            // Between orders max (s): Upper end of the time between orders.
            OrderGapMax = Fix(7f);
            // Bot order range (m): A bot only gives an order within this range and in sight.
            AiOrderRange = Fix(15f);
            // Give up custody after busy (s): Pulled into another fight this long, a captor stops guarding; the
            // prisoner is on his own and the hold-fire stays as decided.
            BusyRelease = Fix(12f);
            // Back to guarding after quiet (s): After a fight he goes back to guarding once no enemy is in sight
            // and no fire came in for this long.
            QuietBeforeGuarding = Fix(2.5f);
            // Fight at least (s): Once he turns to a threat he stays on it at least this long (no flip-flopping).
            MinEngageSeconds = Fix(3f);
            // Captors look around: A guarding captor glances away now and then. Each glance is a real opening the
            // prisoner can see.
            CaptorGlances = Fix(true);
            // Ending: linger min (s): How long a captor stays once nothing is left to do, before the ending he
            // chose (cautious men longer).
            LingerMin = Fix(2f);
            // Ending: linger max (s): Upper end of the linger time.
            LingerMax = Fix(9f);
            // Ending: walk away weight: Base weight of simply walking off (the prisoner is left standing or
            // kneeling) against telling him to go.
            WalkAwayChance = Fix(0.45f);
            // Ending: no recapture for (s): After a captor lets a man go, walks away or ignores him, he and his
            // squad don't take the same man again for this long, and the man doesn't give up to them again.
            // Fighting stays possible.
            NoRecaptureSeconds = Fix(60f);
            // Gear: appetite: Base appetite for an item worth taking, before personality (Rats most, cautious men
            // least).
            LootChance = Fix(0.6f);
            // Gear: worth taking from (roubles): Handbook value below which an item isn't worth the walk, unless
            // it fills an empty slot of his.
            LootMinValue = Fix(8000f);
            // Gear: items per prisoner: Most items a captor takes from one prisoner.
            LootMaxItems = Fix(3);
            // Gear: risk accepted: How much loss of control he accepts to fetch an item (0: only with cover or the
            // prisoner kneeling and turned away; 1: regardless).
            LootRisk = Fix(0.5f);
            // Gear: collect demanded weapons: Weapons the prisoner dropped because this captor demanded it are
            // always wanted and fetched first, when they fit and the walk is safe enough. Off: weighed like any
            // other item.
            CollectDemanded = Fix(true);
            // Gear: risk accepted for weapons: Like Gear: risk accepted, for the weapons he made him drop.
            DemandedRisk = Fix(0.9f);
            // Gear: knife pick-up chance: Base chance a captor bothers with a dropped knife (more if he has none);
            // leaving it is final.
            MeleePickupChance = Fix(0.3f);
            // Gear: fetch after release: Gear he wanted but didn't dare fetch while guarding is picked up once the
            // released man is well away, if nothing threatens him.
            LootAfterRelease = Fix(true);
            // Gear: give up fetching after (s): Per item.
            LootTimeLimit = Fix(20f);
            // Gear: step beside it: A captor fetching an item stands beside it (clear of the prisoner and walls)
            // instead of walking onto it. Off: walks straight to the item.
            LootStandBeside = Fix(true);
            // Gear: close by within (m): Walking distance within which an item counts as close; farther items get
            // a deliberate decision.
            LootNearDistance = Fix(4f);
            // Gear: never farther than (m): Items farther than this (walking distance) are left where they are.
            LootMaxDistance = Fix(30f);
            // Gear: distance weight: How much the walk counts against fetching a distant item. 0: distance costs
            // nothing.
            LootDistanceWeight = Fix(1f);
            // Gear: reweigh after (s): A postponed item is weighed again this often, or as soon as the situation
            // changes.
            LootReweighSeconds = Fix(4f);
            // Gear: postpone at most: After this many postponements he stops weighing it while he guards the man.
            LootMaxPostpone = Fix(3);
            // Gear: sees it land within (m): He only knows where an item lies if he saw it land there; otherwise
            // he looks for it for a while.
            LootSightRange = Fix(40f);
            // Gear: search for (s): How long he looks for an item he never saw land.
            LootSearchSeconds = Fix(12f);
            // Judgement: rival faction weight: Multiplies every lethal chance when captor and prisoner are rivals:
            // BEAR and USEC, or a Scav and a PMC.
            RivalWeight = Fix(1.4f);
            // Judgement: he shot me weight: Multiplies the lethal chance when this prisoner hit him or his squad
            // recently.
            ViolenceWeight = Fix(2.5f);
            // Judgement: remembers being shot (s): How long being hit by this man counts.
            ViolenceMemory = Fix(120f);
            // Judgement: kept a weapon weight: Multiplies the lethal chance when he saw the prisoner keep a weapon
            // back.
            IncompleteWeight = Fix(1.8f);
            // Judgement: refusal turns lethal: Base chance he opens fire when the prisoner still keeps a weapon
            // after repeated demands.
            RefusalLethal = Fix(0.25f);
            // Judgement: lethal cap: Cap on any one lethal decision.
            ExecuteMax = Fix(0.85f);
            // Squad: hears it within (m): Squadmates this close follow a decision to spare or ignore a man
            // (custody reaches the whole squad).
            SquadNoticeRadius = Fix(80f);
            // Squad: refuses anyway chance: Chance a squadmate doesn't go along with his squad's decision. 0
            // forbids it.
            SquadRejectChance = Fix(0.02f);
            // Squad: watch him for (s): Idle squadmates of the captor near the prisoner stand and watch him this
            // long. 0: never.
            WatchSeconds = Fix(15f);
            // Others: notice within (m): Other bots notice a surrendered man this close.
            ObserverRadius = Fix(50f);
            // Others: hold fire chance: Base chance a bot holds fire at a man with his hands up, before
            // personality, danger and what he has seen him do.
            ObserverRespect = Fix(0.8f);
            // Others: let him run chance: Base chance a bot that spared him lets him run unarmed instead of
            // firing.
            FleeingRespect = Fix(0.7f);
            // Hold-fire decision kept for (s): A decision about a surrendered man is kept this long unless
            // something meaningful changes (he draws, hits someone, runs).
            RestraintMemory = Fix(120f);
            // Hold fire after an unarmed release (s): Bots that held fire at a man keep holding it this long after
            // he is let go unarmed, so his ex-captor deals with whoever is shooting instead. Ends at once if he
            // takes a weapon in his hands. 0: off.
            ExPrisonerHoldFire = Fix(30f);
            // Cover: distance from prisoner (m): Where the covering squadmate prefers to stand, off to the side of
            // the captor.
            GuardDistance = Fix(6f);
            // Cover: captor waits (s): Before fetching gear or closing in, a captor whose cover isn't in place
            // waits this long, then goes ahead. 0: never waits.
            CoverWait = Fix(6f);
            // Cover: reaction time (s): How fast the covering squadmate reacts to a prisoner going for a weapon
            // (slower from the corner of his eye or while moving).
            GuardReaction = Fix(0.3f);
            // Cover: guard looks around: The covering squadmate looks out now and then; those moments are real
            // openings for the prisoner.
            GuardScans = Fix(true);
            // Cover: leave role after fighting (s): A covering squadmate drawn into a fight for longer than this
            // leaves the role; another may take it.
            GuardGiveUp = Fix(12f);
        }
    }
}
