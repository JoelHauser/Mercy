using BepInEx.Configuration;
using UnityEngine;

using KeyboardShortcut = BepInEx.Unity.IL2CPP.Configuration.KeyboardShortcut;

namespace Mercy
{
    // F12 section "7. Debugging": debug keys, logs, profiling, scenarios.
    // Bound in display order: common settings first, advanced ones (hidden until the menu's
    // Show advanced switch is on) after. Generated from one layout table in 0.28.0; edit here now.
    // Key names must never contain = \ " ' [ ] (BepInEx throws in Awake; scripts\pack.ps1 checks).
    // Renaming a key or moving it to another section needs a line in Settings.Layout.cs Moves.
    internal static partial class Settings
    {
        internal static ConfigEntry<bool> DebugKeys;
        internal static Fixed<KeyboardShortcut> SurrenderKey;
        internal static Fixed<KeyboardShortcut> OpeningKey;
        internal static Fixed<KeyboardShortcut> LeaveKey;
        internal static Fixed<KeyboardShortcut> SurrenderToBotKey;
        internal static Fixed<KeyboardShortcut> IgnoreKey;
        internal static ConfigEntry<bool> Overlay;
        internal static ConfigEntry<bool> ScenariosEnabled;
        internal static ConfigEntry<KeyboardShortcut> ScenarioKey;
        internal static ConfigEntry<bool> VerboseLogs;
        internal static ConfigEntry<bool> Profile;
        internal static Fixed<KeyboardShortcut> ForceRunKey;
        internal static ConfigEntry<KeyboardShortcut> MidRunKey;      // 1.1.1 (Joel asked for it)
        internal static ConfigEntry<bool> StopLeftoverMove;            // 1.1.1 (Joel asked for it)
        internal static ConfigEntry<KeyboardShortcut> ProneKey;       // 1.1.1 (Joel asked for it)
        internal static ConfigEntry<KeyboardShortcut> WaveKey;        // 1.1.1 (Joel asked for it)
        internal static ConfigEntry<KeyboardShortcut> KnockdownKey;   // 1.1.1 (Joel asked for it)
        internal static Fixed<KeyboardShortcut> ForceGrabKey;
        internal static Fixed<KeyboardShortcut> KillKey;
#if ALLIES
        internal static Fixed<KeyboardShortcut> BefriendKey;
        internal static Fixed<KeyboardShortcut> BetrayKey;
#endif
        internal static Fixed<KeyboardShortcut> HandsOnHeadKey;
        internal static Fixed<KeyboardShortcut> TurnKey;
        internal static Fixed<float> DebugKeyDistance;
        internal static Fixed<float> DebugOpeningSeconds;
        internal static Fixed<bool> DebugOrderBotPrisoners;
        internal static ConfigEntry<bool> NerveOverride;
        internal static ConfigEntry<float> NerveOverrideValue;
        internal static Fixed<ComplianceChoice> ComplianceTest;
        internal static Fixed<float> ErrorLogCooldown;
        internal static Fixed<bool> LogDecisions;
        internal static Fixed<bool> LogRestraint;
        internal static Fixed<bool> LogJudgement;
        internal static Fixed<bool> LogLoot;
        internal static Fixed<bool> LogSquadCover;
        internal static Fixed<bool> LogFireBreak;
        internal static Fixed<bool> LogEncounter;
        internal static Fixed<bool> LogEscape;
        internal static Fixed<bool> LogVoice;
        internal static Fixed<bool> LogGestures;
        internal static Fixed<bool> LogAttention;
        internal static Fixed<bool> LogKneel;
        internal static Fixed<bool> LogPose;
        internal static Fixed<float> ReleaseWatchSeconds;
        internal static Fixed<float> ProfileSeconds;
        internal static Fixed<KeyboardShortcut> ScenarioUp;
        internal static Fixed<KeyboardShortcut> ScenarioDown;
        internal static Fixed<KeyboardShortcut> ScenarioLess;
        internal static Fixed<KeyboardShortcut> ScenarioMore;
        internal static Fixed<KeyboardShortcut> ScenarioConfirm;
        internal static Fixed<bool> ScenarioOverlay;
        internal static Fixed<bool> ScenarioConcurrent;
        internal static Fixed<int> ScenarioMaxBots;
        internal static Fixed<float> ScenarioSpawnTimeout;
        internal static Fixed<bool> ScenarioNoSpawnMagCheck;
        internal static Fixed<bool> ScenarioStaging;
        internal static Fixed<float> ScenarioSlowSpawn;
        internal static Fixed<bool> KneelGizmos;
        internal static Fixed<KeyboardShortcut> KneelKey;
        internal static Fixed<KeyboardShortcut> StandKey;
        internal static Fixed<KeyboardShortcut> KneelLoopKey;
        internal static Fixed<KeyboardShortcut> KneelInterruptKey;
        internal static Fixed<KeyboardShortcut> KneelUrgentKey;
        internal static Fixed<int> KneelTestCycles;
        internal static Fixed<KneelInterrupt> KneelTestInterrupt;
        internal static Fixed<KneelInterruptDuring> KneelTestDuring;
        internal static Fixed<float> KneelTestAt;
        internal static Fixed<KneelStyleChoice> KneelTestStyle;
        internal static Fixed<KneelRiseChoice> KneelTestRise;
        internal static Fixed<KneelBraceChoice> KneelTestBrace;
        internal static Fixed<KneelEscapeChoice> KneelTestEscape;
        internal static Fixed<KneelPoseIsolate> KneelPoseIsolate;
        internal static Fixed<bool> KneelBracePalmFlip;
        internal static Fixed<bool> HeadNeutralTest;
        private static ConfigEntry<int> ConfigVersion;

        private static void BindDebugging(ConfigFile c)
        {
            DebugKeys = c.Bind(S7, "Debug keys", false,
                Text("Turns on the debug keys in this section (the keys are listed under Show advanced). Each acts only on the bot under your crosshair.", false));
            // Key: surrender: The bot under your crosshair surrenders.
            SurrenderKey = Fix(new KeyboardShortcut(KeyCode.LeftBracket));
            // Key: give an opening: The held bot under your crosshair treats you as not covering him for a few
            // seconds; his own rolls decide what he does.
            OpeningKey = Fix(new KeyboardShortcut(KeyCode.RightBracket));
            // Key: pretend you left: The held bot under your crosshair acts as if you walked off.
            LeaveKey = Fix(new KeyboardShortcut(KeyCode.Backspace));
            // Key: surrender to his enemy: The bot under your crosshair gives up to the bot he is fighting, and
            // that bot decides what to do.
            SurrenderToBotKey = Fix(new KeyboardShortcut(KeyCode.LeftBracket, KeyCode.LeftControl));
            // Key: captor ignores him: The bot the held man under your crosshair gave up to ignores the surrender
            // now (the roll skipped; everything after is real).
            IgnoreKey = Fix(new KeyboardShortcut(KeyCode.M, KeyCode.LeftControl));
            Overlay = c.Bind(S7, "Overlay", false,
                Text("Lists every held bot: phase, order, nerve, arms.", false));
            ScenariosEnabled = c.Bind(S7, "Scenario tools", false,
                Text("Debug only, spawns bots. On: the scenario key opens the scenario menu in a raid to spawn a test encounter, watch it and clean it up. Does nothing when off.", false));
            ScenarioKey = c.Bind(S7, "Scenario menu key", KeyboardShortcut.Empty,
                Text("Opens and closes the scenario menu (unbound by default).", false));
            VerboseLogs = c.Bind(S7, "Verbose logs", false,
                Text("Logs every roll, including the ones that change nothing.", false));
            Profile = c.Bind(S7, "Profile", false,
                Text("Costs nothing when off. On: logs frame times, GC activity and this mod's own cost, for comparing runs with the mod on and off.", false));
            MidRunKey = c.Bind(S7, "Test: surrender mid-run key", new KeyboardShortcut(KeyCode.LeftBracket, KeyCode.LeftShift),
                Text("Needs Debug keys on. The bot under your crosshair runs straight ahead the way SAIN moves bots, then surrenders while still running. Order Get down while he moves to test kneeling.", false));
            ProneKey = c.Bind(S7, "Test: surrender lying down key", new KeyboardShortcut(KeyCode.RightBracket, KeyCode.LeftShift),
                Text("Needs Debug keys on. The bot under your crosshair lies down, surrenders once he is down, then is laid down again five times after he gets up. He should end up on his feet, and the order menu should work while he is down.", false));
            WaveKey = c.Bind(S7, "Test: wave key", new KeyboardShortcut(KeyCode.Backspace, KeyCode.LeftShift),
                Text("Needs Debug keys on. The held bot under your crosshair waves to his captor as soon as he can (no roll). The log says why if he can't yet.", false));
            KnockdownKey = c.Bind(S7, "Test: surrender after a knockdown key", new KeyboardShortcut(KeyCode.RightBracket, KeyCode.LeftControl, KeyCode.LeftShift),
                Text("Needs Debug keys and Euphoria-Style Ragdolls. Arms the bot under your crosshair: knock him down within 30 s (shoot him) and he surrenders to you the moment he's back on his feet, never while he's down.", false));
            StopLeftoverMove = c.Bind(S7, "Test: stop leftover movement", true,
                Text("Leave on. On: a bot stops where he gives up. Off: the old behaviour, a bot that gave up while running keeps going (walks off with his hands up, slides on his knees). For comparing with the key above.", false));
            // Key: force run: The held bot under your crosshair runs now (no roll).
            ForceRunKey = Fix(new KeyboardShortcut(KeyCode.Backspace, KeyCode.LeftControl));
            // Key: force gun grab: The held bot under your crosshair scrambles for his dropped gun now (no roll),
            // if it's there and reachable.
            ForceGrabKey = Fix(new KeyboardShortcut(KeyCode.RightBracket, KeyCode.LeftControl));
#if ALLIES
            // Key: make friendly: The bot under your crosshair and his squad become friendly to you now, as if you
            // had treated him and let him go (allies testing).
            BefriendKey = Fix(new KeyboardShortcut(KeyCode.Y, KeyCode.LeftControl));
            // Key: ally turns on you: The ally under your crosshair turns on you now (betrayal testing).
            BetrayKey = Fix(new KeyboardShortcut(KeyCode.B, KeyCode.LeftControl));
#endif
            // Key: captor decides to kill: The bot captor under your crosshair (or the captor of the prisoner
            // under it) makes the lethal decision now; what follows is real and logged.
            KillKey = Fix(new KeyboardShortcut(KeyCode.U, KeyCode.LeftControl));
            // Key: hands on head: The held bot under your crosshair gets Hands on head (or Hands up), from any
            // distance.
            HandsOnHeadKey = Fix(new KeyboardShortcut(KeyCode.J, KeyCode.LeftControl));
            // Key: turn around: The held bot under your crosshair gets Turn around, from any distance.
            TurnKey = Fix(new KeyboardShortcut(KeyCode.T, KeyCode.LeftControl));
            // Key range (m): How far the debug keys reach.
            DebugKeyDistance = Fix(60f);
            // Opening lasts (s): How long the opening key's opening lasts.
            DebugOpeningSeconds = Fix(6f);
            // Order prisoners held by bots: Debug keys on only: the order menu also opens on a man held by a bot,
            // marked DEBUG; your first order takes him over cleanly.
            DebugOrderBotPrisoners = Fix(true);
            NerveOverride = c.Bind(S7, "Override nerve", false,
                Text("Every bot uses the value below instead of his own roll, live.", true));
            NerveOverrideValue = c.Bind(S7, "Nerve value", 0.5f,
                Range("The nerve every bot uses while Override nerve is on.", 0f, 1f, true));
            // Test: Drop your weapons answer: Forces the prisoner's answer to Drop your weapons (Auto: his own
            // decision).
            ComplianceTest = Fix(ComplianceChoice.Auto);
            // Repeat errors every (s): The same error is logged at most this often.
            ErrorLogCooldown = Fix(10f);
            // Log: decisions: Each choice a held bot makes with its main reasons.
            LogDecisions = Fix(true);
            // Log: hold-fire decisions: Every hold-fire decision with its reasons. A bot that fires anyway is
            // always logged as RESTRAINT LEAK.
            LogRestraint = Fix(true);
            // Log: captor judgement: Every lethal decision point with its inputs, and how a kill decision is
            // carried out.
            LogJudgement = Fix(true);
            // Log: gear decisions: Each item a captor weighs and each pick-up's result.
            LogLoot = Fix(true);
            // Log: squad cover: Who covers whom, coverage gained and lost, what the guard sees and does.
            LogSquadCover = Fix(true);
            // Log: incoming fire: What broke a hold-up, each side's reaction and the prisoner's choice under fire.
            LogFireBreak = Fix(true);
            // Log: encounter endings: Captor wrap-up decisions, ignored surrenders and truces, hand-backs, being
            // left, gear demands.
            LogEncounter = Fix(true);
            // Log: escapes: Escape destinations, refused weapon recoveries, hand-backs, keep-away legs, renewed
            // hostility.
            LogEscape = Fix(true);
            // Log: voice: Every line said and whether audio actually started (or why not).
            LogVoice = Fix(true);
            // Log: gestures: Wiggle and middle finger rolls, starts, skips and interruptions.
            LogGestures = Fix(true);
            // Log: attention: Each glance and each change of demeanor.
            LogAttention = Fix(false);
            // Log: kneeling: Kneel starts, finishes (with a timeline), reversals, fallbacks and interruptions.
            LogKneel = Fix(true);
            // Log: pose diagnostics: Once a second per kneeling bot: the angles that twist or turn him.
            LogPose = Fix(false);
            // Log: released bot for (s): After a hand-back, log lines at +15 s, +30 s and this say where he is and
            // which AI drives him. 0: off.
            ReleaseWatchSeconds = Fix(60f);
            // Profile report every (s): How often the profile report is logged.
            ProfileSeconds = Fix(10f);
            // Scenario: menu up: While the scenario menu is open.
            ScenarioUp = Fix(new KeyboardShortcut(KeyCode.UpArrow));
            // Scenario: menu down: While the scenario menu is open.
            ScenarioDown = Fix(new KeyboardShortcut(KeyCode.DownArrow));
            // Scenario: previous value: While the scenario menu is open.
            ScenarioLess = Fix(new KeyboardShortcut(KeyCode.LeftArrow));
            // Scenario: next value: While the scenario menu is open.
            ScenarioMore = Fix(new KeyboardShortcut(KeyCode.RightArrow));
            // Scenario: activate: Launches, fires an event, or runs the highlighted action.
            ScenarioConfirm = Fix(new KeyboardShortcut(KeyCode.Return));
            // Scenario: overlay: While a scenario runs: participants, relationships, phases and a short timeline,
            // top left.
            ScenarioOverlay = Fix(true);
            // Scenario: allow several at once: Off: a scenario can only be launched when none is running.
            ScenarioConcurrent = Fix(false);
            // Scenario: bots at most: Across all running scenarios; a launch that would exceed it is refused.
            ScenarioMaxBots = Fix(12);
            // Scenario: spawn timeout (s): A participant not spawned and active within this is reported as failed
            // and the launch cleaned up.
            ScenarioSpawnTimeout = Fix(30f);
            // Scenario: no magazine check on spawn: Scenario bots only: the magazine check at spawn is postponed.
            // Raid bots are not touched.
            ScenarioNoSpawnMagCheck = Fix(true);
            // Scenario: hold bots until all are ready: Scenario bots stand still until every participant is placed
            // and active, then all start together.
            ScenarioStaging = Fix(true);
            // Scenario: delay one spawn (s): Holds the last participant's activation this long, to test staging.
            // 0: off.
            ScenarioSlowSpawn = Fix(0f);
            // Kneel: gizmos: With the overlay on: marks the knees, feet and hands of kneeling bots on screen.
            KneelGizmos = Fix(false);
            // Kneel test: kneel key: The held bot under your crosshair gets Get down, from any distance.
            KneelKey = Fix(new KeyboardShortcut(KeyCode.K, KeyCode.LeftControl));
            // Kneel test: stand key: The On your feet order, the same way.
            StandKey = Fix(new KeyboardShortcut(KeyCode.K, KeyCode.LeftShift));
            // Kneel test: loop key: Kneel, hold, stand, hold, repeated Kneel test: cycles times. Any real order
            // stops it.
            KneelLoopKey = Fix(new KeyboardShortcut(KeyCode.K, KeyCode.LeftAlt));
            // Kneel test: interrupt key: Starts the chosen transition and interrupts it at the chosen point with
            // the chosen event.
            KneelInterruptKey = Fix(new KeyboardShortcut(KeyCode.K, KeyCode.LeftControl, KeyCode.LeftShift));
            // Kneel test: urgent rise key: A kneeling bot under the crosshair gets up for real (Escape: forced
            // run; Defensive: forced draw or a simulated hit).
            KneelUrgentKey = Fix(new KeyboardShortcut(KeyCode.K, KeyCode.LeftControl, KeyCode.LeftAlt));
            // Kneel test: cycles: Repeats of the loop key.
            KneelTestCycles = Fix(3);
            // Kneel test: interruption: Reverse: the opposite order. Hit: a simulated hit (no damage). Run: forced
            // run. Draw: forced draw. Kill: kills him.
            KneelTestInterrupt = Fix(KneelInterrupt.Reverse);
            // Kneel test: interrupts: Which transition the interruption test runs.
            KneelTestDuring = Fix(KneelInterruptDuring.GoingDown);
            // Kneel test: interrupt at: How far into that transition (0 start, 1 end).
            KneelTestAt = Fix(0.5f);
            // Kneel test: style: Forces the descent style for every kneel. Auto: chosen by the bot.
            KneelTestStyle = Fix(KneelStyleChoice.Auto);
            // Kneel test: rise: Forces the rise for an ordered stand-up. Auto: compliant for orders.
            KneelTestRise = Fix(KneelRiseChoice.Auto);
            // Kneel test: brace: Always / Never forces the knee brace on rises.
            KneelTestBrace = Fix(KneelBraceChoice.Auto);
            // Kneel test: escape outcome: When a bot escaping from his knees is covered again: forces what he
            // does. Auto: his own roll.
            KneelTestEscape = Fix(KneelEscapeChoice.Auto);
            // Kneel test: pose isolate: Turns one part of the kneeling pose off to see which one distorts it. All:
            // normal.
            KneelPoseIsolate = Fix(Mercy.KneelPoseIsolate.All);
            // Kneel test: brace palm flip: Turns the bracing hand over, if the back of the hand shows on the
            // thigh.
            KneelBracePalmFlip = Fix(false);
            // Head neutral test: Every held man only looks at his captor: no glances, tilt, tremble, flinch or
            // gestures.
            HeadNeutralTest = Fix(false);
            ConfigVersion = c.Bind(S7, "Config version (set by the mod)", 0,
                new ConfigDescription("Which default changes have been applied to this file. Not a setting.", null,
                    new ConfigurationManagerAttributes { Browsable = false, Order = --_order }));
        }
    }
}
