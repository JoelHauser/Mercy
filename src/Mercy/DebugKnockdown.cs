using System.Collections.Generic;
using EFT;
using UnityEngine;

namespace Mercy
{
    // 1.1.1 debug: "Test: surrender after a knockdown key" (Forge issue #2, Euphoria-Style Ragdolls). Arms
    // the bot under the crosshair: knock him down (shoot him; Euphoria's knockdown chance decides) within
    // WaitForDown seconds, and he tries to surrender to you every frame from then on. While Euphoria has
    // his body each try is refused (logged once); the moment it lets him up the surrender goes through,
    // and the log gives the time from "Euphoria let go" to "hands up". Never knocked down: nothing happens.
    internal static class DebugKnockdown
    {
        private const float WaitForDown = 30f;
        private const float WaitForUp = 60f;

        private sealed class Test
        {
            internal Player Bot, By;
            internal float Armed, DownAt = -1f, UpAt = -1f;
        }

        private static readonly List<Test> Tests = new List<Test>();

        internal static bool Any => Tests.Count > 0;

        internal static string Start(Player bot, Player me)
        {
            if (!EuphoriaAdapter.Present) return "Euphoria-Style Ragdolls isn't installed (or its knockdown check wasn't found): nothing to test";
            if (!NaturalSurrender.Eligible(bot)) return "not a Scav or PMC, can't surrender";
            if (SurrenderRegistry.HoldsBot(bot)) return "already surrendered (let him go first)";
            for (int i = 0; i < Tests.Count; i++) if (Tests[i].Bot == bot) return "already armed";
            Tests.Add(new Test { Bot = bot, By = me, Armed = Time.time });
            bool down = EuphoriaAdapter.Down(bot);
            if (down) MercyPlugin.Log.LogInfo($"Debug surrender after a knockdown: {bot.Profile?.Nickname} is down already; waiting for Euphoria to let him up");
            return down ? "is knocked down already: surrenders the moment he's up" : $"armed: knock him down within {WaitForDown:0} s (shoot him); he surrenders the moment he's up";
        }

        // Runtime.Update, every frame while a test is armed.
        internal static void Tick()
        {
            float now = Time.time;
            for (int i = Tests.Count - 1; i >= 0; i--)
            {
                Test t = Tests[i];
                string name = t.Bot?.Profile?.Nickname;
                if (t.Bot == null || !Perception.Alive(t.Bot)) { MercyPlugin.Log.LogInfo($"Debug surrender after a knockdown: {name} died, test ended"); Tests.RemoveAt(i); continue; }
                if (SurrenderRegistry.HoldsBot(t.Bot)) { Tests.RemoveAt(i); continue; }
                bool down = EuphoriaAdapter.Down(t.Bot);
                if (down)
                {
                    if (t.DownAt < 0f)
                    {
                        t.DownAt = now;
                        MercyPlugin.Log.LogInfo($"Debug surrender after a knockdown: {name} knocked down; tries to surrender every frame, refused while Euphoria has him");
                        // One try now, to show the refusal line in the log.
                        SurrenderRegistry.Surrender(t.Bot, t.By, "debug key: after a knockdown (while down)", source: SurrenderSource.DebugKey);
                    }
                    if (now - t.DownAt > WaitForUp) { MercyPlugin.Log.LogInfo($"Debug surrender after a knockdown: {name} still down after {WaitForUp:0} s, test ended"); Tests.RemoveAt(i); }
                    continue;
                }
                if (t.DownAt < 0f)
                {
                    if (now - t.Armed > WaitForDown) { MercyPlugin.Log.LogInfo($"Debug surrender after a knockdown: {name} wasn't knocked down within {WaitForDown:0} s, test ended"); Tests.RemoveAt(i); }
                    continue;
                }
                if (t.UpAt < 0f) t.UpAt = now;
                SurrenderRegistry.Surrender(t.Bot, t.By, "debug key: after a knockdown", source: SurrenderSource.DebugKey);
                if (SurrenderRegistry.HoldsBot(t.Bot))
                    MercyPlugin.Log.LogInfo($"Debug surrender after a knockdown: {name} surrendered {now - t.UpAt:0.00} s after Euphoria let him up ({now - t.DownAt:0.0} s after he went down)");
                else
                    MercyPlugin.Log.LogInfo($"Debug surrender after a knockdown: {name} is up but didn't surrender (see the line above for why)");
                Tests.RemoveAt(i);
            }
        }

        internal static void Clear() => Tests.Clear();
    }
}
