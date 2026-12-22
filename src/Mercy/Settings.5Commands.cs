using BepInEx.Configuration;
using UnityEngine;

using KeyboardShortcut = BepInEx.Unity.IL2CPP.Configuration.KeyboardShortcut;

namespace Mercy
{
    // F12 section "5. Commands and dialogue": the order menu, orders, compliance, voice.
    // Bound in display order: common settings first, advanced ones (hidden until the menu's
    // Show advanced switch is on) after. Generated from one layout table in 0.28.0; edit here now.
    // Key names must never contain = \ " ' [ ] (BepInEx throws in Awake; scripts\pack.ps1 checks).
    // Renaming a key or moving it to another section needs a line in Settings.Layout.cs Moves.
    internal static partial class Settings
    {
        internal static ConfigEntry<KeyboardShortcut> MenuKey;
        internal static ConfigEntry<KeyboardShortcut> NextKey;
        internal static ConfigEntry<KeyboardShortcut> PrevKey;
        internal static ConfigEntry<bool> InteractOpensMenu;
        internal static ConfigEntry<NumberKeysMode> NumberKeysChoice;
        internal static Fixed<bool> WheelSelect;
        internal static ConfigEntry<float> MenuScale;
        internal static ConfigEntry<bool> Hints;
        internal static ConfigEntry<bool> HideUi;
        internal static ConfigEntry<KeyboardShortcut> HideUiKey;
        internal static ConfigEntry<bool> DemandEnabled;
        internal static ConfigEntry<KeyboardShortcut> DemandKey;
        internal static Fixed<bool> KneelEnabled;
        internal static Fixed<bool> HandsOnHeadOrder;
        internal static Fixed<bool> TurnOrder;
        internal static Fixed<bool> KitOrder;
        internal static Fixed<bool> ArmourOrder;
        internal static Fixed<bool> FollowOrder;
        internal static Fixed<bool> PartialCompliance;
        internal static ConfigEntry<bool> BotVoice;
        internal static Fixed<bool> Chatter;
        internal static Fixed<bool> Acknowledge;
        internal static Fixed<bool> DefiantRemarks;
        internal static ConfigEntry<bool> CaptorSpeech;
        internal static ConfigEntry<bool> CommandSpeech;
        internal static Fixed<float> InteractionRange;
        internal static Fixed<float> FollowDistance;
        internal static Fixed<float> FollowTolerance;
        internal static Fixed<float> FollowCatchUp;
        internal static Fixed<float> StayWait;
        internal static Fixed<bool> MoveThereOrder;
        internal static Fixed<float> MoveThereRange;
        internal static Fixed<bool> PatchUpOrder;
        internal static Fixed<bool> TakeDroppedMeds;
        internal static Fixed<bool> TreatedTrust;
        internal static Fixed<float> TreatedTruce;
#if ALLIES
        internal static ConfigEntry<bool> TreatedFriendly;
        internal static ConfigEntry<bool> AlliesEnabled;
        internal static ConfigEntry<bool> AllyLoot;
        internal static Fixed<float> AllyShoutRange;
        internal static Fixed<float> AllyFollowDistance;
        internal static Fixed<float> AllyCatchUp;
        internal static Fixed<float> AllyDefendRadius;
        internal static Fixed<float> AllyBetrayal;
        internal static Fixed<float> AllyLootValue;
        internal static ConfigEntry<int> AllyPriority;
#endif
        internal static Fixed<float> DropItemDelay;
        internal static Fixed<bool> KneelHandsOnHead;
        internal static Fixed<bool> TurnFromKneeling;
        internal static Fixed<float> DemandRange;
        internal static Fixed<float> DemandCooldown;
        internal static Fixed<float> DemandWindow;
        internal static Fixed<float> DemandPressure;
        internal static Fixed<float> DemandChanceBoost;
        internal static Fixed<float> KeepWeaponChance;
        internal static Fixed<float> KeepOnlyWeapon;
        internal static Fixed<float> RepeatComply;
        internal static Fixed<float> RepeatEscalate;
        internal static Fixed<float> KeptDrawBoost;
        internal static Fixed<int> CaptorRepeats;
        internal static Fixed<float> HolsterSeenWithin;
        internal static Fixed<float> VoiceCooldown;
        internal static Fixed<float> ChatterMin;
        internal static Fixed<float> ChatterMax;
        internal static Fixed<float> ChatterChance;
        internal static Fixed<float> ReplyChance;
        internal static Fixed<float> ChatterRadius;
        internal static Fixed<float> ChatterGap;
        internal static Fixed<float> AckDelayMin;
        internal static Fixed<float> AckDelayMax;
        internal static Fixed<float> CaptorVoiceGap;
        internal static Fixed<bool> SquadFloor;
        internal static Fixed<float> SquadFloorGap;

        private static void BindCommands(ConfigFile c)
        {
            MenuKey = c.Bind(S5, "Menu key", new KeyboardShortcut(KeyCode.Slash),
                Text("Opens the order menu while you look at a held bot; press again to give the highlighted order.", false));
            NextKey = c.Bind(S5, "Next order key", new KeyboardShortcut(KeyCode.Period),
                Text("Moves the highlight down.", false));
            PrevKey = c.Bind(S5, "Previous order key", new KeyboardShortcut(KeyCode.Equals),
                Text("Moves the highlight up.", false));
            InteractOpensMenu = c.Bind(S5, "Interact key opens the menu", true,
                Text("Looking at a held man within order range: your Interact key (F unless rebound) opens the menu and gives the highlighted order. The key is kept from the game meanwhile, so it never also opens a door or loots.", false));
            NumberKeysChoice = c.Bind(S5, "Number keys", NumberKeysMode.Numpad,
                Text("While the menu is open, 1-9 give the numbered order and 0 closes it; the hotbar ignores those keys meanwhile. Numpad: the numpad works too. Off: no number keys.", false));
            // Mouse wheel selects: While the menu is open the mouse wheel moves the highlight (and doesn't change
            // your walking speed).
            WheelSelect = Fix(true);
            MenuScale = c.Bind(S5, "Menu size", 1f,
                Range("On top of the automatic scaling to your screen height.", 0.6f, 2f, false));
            Hints = c.Bind(S5, "On-screen hints", true,
                Text("A small prompt when you can give orders, and debug confirmations.", false));
            HideUi = c.Bind(S5, "Hide all Mercy UI", false,
                Text("For screenshots and recording: nothing of Mercy's is drawn (hints, overlay, scenario menu and panel), and the order menu is off, so your interact key works as normal next to prisoners. Debug and scenario keys still work. Toggle it in a raid with the key below.", false));
            HideUiKey = c.Bind(S5, "Hide all Mercy UI key", new KeyboardShortcut(KeyCode.Insert),
                Text("Switches Hide all Mercy UI on and off.", false));
            DemandEnabled = c.Bind(S5, "Stop demand", false,
                Text("Saying the game's Stop line to a bot under your crosshair asks him to surrender: it brings his surrender check forward and adds pressure; it doesn't make him comply.", false));
            DemandKey = c.Bind(S5, "Shout Stop key", KeyboardShortcut.Empty,
                Text("Optional. Makes your character say the Stop line; counts as the same demand.", false));
            // Kneel on Get down: Get down puts him on both knees with his hands behind his head; On your feet
            // brings him back up. Off (or where the ground doesn't allow it): a crouch with hands up.
            KneelEnabled = Fix(true);
            // Hands on head order: The menu offers Hands on head (and Hands up to undo it). A man still holding
            // something drops it first.
            HandsOnHeadOrder = Fix(true);
            // Turn around order: The menu offers Turn around: he turns his back to whoever gave the order and
            // stays that way.
            TurnOrder = Fix(true);
            // Kit order: The menu offers the order to drop his kit.
            KitOrder = Fix(true);
            // Armour order: The menu offers the order to drop his armour.
            ArmourOrder = Fix(true);
            // Follow order: The menu offers Follow me.
            FollowOrder = Fix(true);
            // Stay: waits for you (s): After Stay or Get down he waits this long even if you walk off or out of
            // his sight (bold men a little less). Then the usual rules apply.
            StayWait = Fix(90f);
            // Move there order: The menu offers Move there (8): aim at a spot, press the interact key, and he
            // walks there hands up and waits.
            MoveThereOrder = Fix(true);
            // Patch yourself up order: The menu offers Patch yourself up (0): he treats his worst wound with his
            // own meds, arms down while he does.
            PatchUpOrder = Fix(true);
            // Prisoners take meds you drop: Meds you drop near a prisoner: he decides himself whether to pick them
            // up and use them (more likely the worse he's hurt).
            TakeDroppedMeds = Fix(true);
            // Treated prisoners trust you: a man treated with your meds tries less to escape, waits longer when told
            // to stay, and holds his fire at you for a while after you let him go (allies build: is friendly after).
            TreatedTrust = Fix(true);
            // Prisoners may keep a weapon: Drop your weapons covers every gun and his knife. Each time he decides
            // whether to give up all of them or quietly keep one (a sidearm or knife first). Off: he always drops
            // everything.
            PartialCompliance = Fix(true);
            BotVoice = c.Bind(S5, "Bot voice lines", true,
                Text("Held bots use the game's own lines (hold fire, roger, negative...).", false));
            // Talk while held: A held bot sometimes speaks on his own (mutters, asks for help) and replies to what
            // you do. Lines his voice lacks are skipped.
            Chatter = Fix(true);
            // Answer orders out loud: He answers an order (roger, going; negative if he can't) after a short,
            // varied delay.
            Acknowledge = Fix(true);
            // Defiant remarks: Bold bots sometimes insult you instead. Only Scav voices have such lines.
            DefiantRemarks = Fix(true);
            CaptorSpeech = c.Bind(S5, "Captors speak", true,
                Text("Bot captors talk: surrender demands, orders, warnings, hand-overs, in their own voice. The order applies either way.", false));
            CommandSpeech = c.Bind(S5, "Speak your orders", false,
                Text("Your character says a matching line when you give an order from the menu. Never counts as a Stop demand.", false));
            // Order range (m): How close you must be to give orders.
            InteractionRange = Fix(3f);
            // Follow distance (m): How far behind you a following prisoner walks.
            FollowDistance = Fix(2f);
            // Follow slack (m): How far you can move before he walks after you.
            FollowTolerance = Fix(0.5f);
            // Follow catch-up beyond (m): Farther behind you than this, a following prisoner runs to catch up,
            // hands on his head. He walks again once he is close.
            FollowCatchUp = Fix(7f);
            // Move there range (m): How far from him the spot for Move there may be.
            MoveThereRange = Fix(30f);
            // Treated: truce after release (s): After you let go a man you treated, he and you don't fire at each
            // other for this long. Ends at once if either hits the other. 0: no truce.
            TreatedTruce = Fix(120f);
#if ALLIES
            TreatedFriendly = c.Bind(S5, "Treated: friendly for the rest of the raid", true,
                Text("Let go a man you treated with your meds and he is friendly to you for the rest of the raid (a notification says so). Ends if either of you shoots the other.", false));
            AlliesEnabled = c.Bind(S5, "Allies: friendly bots take your orders", true,
                Text("A friendly bot (and his squad) goes back for his gun, then follows you and takes orders from an ally menu: look at him and press the order key, or press it with nobody in front of you to shout to every ally in earshot. He fights anyone who shoots at you. It may all be a front: now and then one turns on you.", false));
            AllyLoot = c.Bind(S5, "Allies: may loot", true,
                Text("With no fight on, allies pick up guns they lack, meds and valuable loose items or things on bodies near where they are.", false));
            // Allies: shout range (m): How far an ally hears a shouted order (half through walls).
            AllyShoutRange = Fix(60f);
            // Allies: follow distance (m): How far behind you a following ally walks (squadmates spread out from
            // there).
            AllyFollowDistance = Fix(4f);
            // Allies: catch-up beyond (m): Farther behind than this, a following ally runs to catch up.
            AllyCatchUp = Fix(10f);
            // Allies: defend radius (m): Allies within this distance hear or see someone shooting at you and fight
            // him.
            AllyDefendRadius = Fix(80f);
            // Allies: betrayal chance: Average chance that a friendly bot is only pretending (weighted by his
            // personality and side); he decides himself when, if ever, to turn. 0: never.
            AllyBetrayal = Fix(0.05f);
            // Allies: loot value floor: Loose or body items worth less than this (handbook roubles) are left,
            // apart from guns he lacks and meds.
            AllyLootValue = Fix(15000f);
            AllyPriority = c.Bind(S5, "Allies: layer priority (restart)", 26,
                IntRange("Above SAIN's combat layers (20-24) and ORBIT (19), below SAIN's avoid-threat layer (80).", 1, 79, true));
#endif
            // Time per dropped item (s): How long each item takes when he drops his kit.
            DropItemDelay = Fix(0.4f);
            // Get down puts hands on head: Get down also puts his hands on his head, unless he was told Hands up
            // during this surrender. Off: Get down never moves his hands.
            KneelHandsOnHead = Fix(true);
            // Turn around from his knees: A kneeling man told to turn gets up, turns and kneels again facing away.
            // Off: the order is refused while he kneels.
            TurnFromKneeling = Fix(true);
            // Stop: range (m): He must be under your crosshair, this close, with a clear line to you.
            DemandRange = Fix(20f);
            // Stop: cooldown (s): Per bot: repeated shouting within this time does nothing more.
            DemandCooldown = Fix(8f);
            // Stop: lasts (s): How long the demand weighs on him (it doesn't stack).
            DemandWindow = Fix(6f);
            // Stop: pressure: Added to his pressure while it lasts; also counts as a reason.
            DemandPressure = Fix(0.2f);
            // Stop: chance boost: Multiplies his chance on the checks while it lasts.
            DemandChanceBoost = Fix(1.5f);
            // Keep one back chance: Base chance on the first demand that he keeps a weapon, before nerve,
            // personality, wounds and how many guns cover him. Never more than 0.6.
            KeepWeaponChance = Fix(0.2f);
            // Keep his only weapon: Multiplies that chance when the weapon he'd keep is his only one.
            KeepOnlyWeapon = Fix(0.4f);
            // Comply when told again: Base chance he hands over what he kept when the demand is repeated.
            RepeatComply = Fix(0.7f);
            // Escalate when told again: Base chance a repeated demand makes a bold man go for the weapon he kept,
            // there and then.
            RepeatEscalate = Fix(0.06f);
            // Kept weapon draw weight: A man who kept a weapon on purpose weighs drawing it this much more when a
            // real opening comes.
            KeptDrawBoost = Fix(1.3f);
            // Captor repeats a demand at most: Times a bot captor who noticed a kept weapon demands it again
            // before he decides what to do.
            CaptorRepeats = Fix(2);
            // Holstered pistol seen within (m): A bot captor notices a pistol left in the holster only this close,
            // in sight.
            HolsterSeenWithin = Fix(4f);
            // Voice cooldown (s): Least time between two lines of one held bot.
            VoiceCooldown = Fix(12f);
            // Talk every min (s): How often he gets a chance to speak on his own, between min and max.
            ChatterMin = Fix(18f);
            // Talk every max (s): Upper end of that interval.
            ChatterMax = Fix(45f);
            // Talk chance: Chance he actually says something at each of those moments.
            ChatterChance = Fix(0.5f);
            // Reply chance: Chance he reacts out loud to something you do.
            ReplyChance = Fix(0.6f);
            // Take turns within (m): Held bots this close to each other don't talk over one another.
            ChatterRadius = Fix(25f);
            // Gap between speakers (s): Pause between two held bots' lines.
            ChatterGap = Fix(1.5f);
            // Answer delay min (s): Delay before he answers an order, between min and max.
            AckDelayMin = Fix(0.4f);
            // Answer delay max (s): Upper end of the answer delay.
            AckDelayMax = Fix(1.2f);
            // Captor line gap (s): Least time between two non-urgent lines of one captor.
            CaptorVoiceGap = Fix(3.5f);
            // One voice per encounter: The captor gives the orders; a covering squadmate only speaks for his role.
            // One line at a time per encounter; urgent warnings interrupt.
            SquadFloor = Fix(true);
            // Gap between voices in an encounter (s): After one man of the encounter finishes a line, another
            // non-urgent line waits this long.
            SquadFloorGap = Fix(1.2f);
        }
    }
}
