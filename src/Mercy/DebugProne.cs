using System.Collections.Generic;
using EFT;
using UnityEngine;

namespace Mercy
{
    // 1.1.1 debug: "Test: surrender lying down key". Reproduces the player's video (a prisoner prone
    // with his hands "up" who took no orders). The bot under the crosshair lies down the game's way
    // (BotLay.IsLay = true), surrenders to you once he is prone, and is then laid down again each
    // time he gets up, ReLays times (more than GetUpFromProne's logged tries), as whatever laid that
    // man down kept doing. Expect: no hands-up pose while he is down, the order menu opens when you
    // look at him lying there, and he ends up on his feet ("was prone; gets to his feet" lines).
    internal static class DebugProne
    {
        private const int ReLays = 5;
        private const float GiveUpAfter = 6f;   // s: never went prone (can't lie here): surrender anyway

        private sealed class Test
        {
            internal Player Bot, By;
            internal float Started, NextLay;
            internal bool Surrendered;
            internal int Lays;
        }

        private static readonly List<Test> Tests = new List<Test>();

        internal static bool Any => Tests.Count > 0;

        internal static string Start(Player bot, Player me)
        {
            if (!NaturalSurrender.Eligible(bot)) return "not a Scav or PMC, can't surrender";
            if (SurrenderRegistry.HoldsBot(bot)) return "already surrendered (let him go first)";
            for (int i = 0; i < Tests.Count; i++) if (Tests[i].Bot == bot) return "already in the test";
            BotOwner o = bot.AIData?.BotOwner;
            if (o?.BotLay == null) return "has no AI to lay down";
            if (bot.UsedSimplifiedSkeleton) return "has a simplified skeleton: the game never lays him down or stands him up";
            Tests.Add(new Test { Bot = bot, By = me, Started = Time.time });
            o.BotLay.IsLay = true;
            return $"lies down, gives up once prone, then is laid down again {ReLays} times after he gets up";
        }

        // Runtime.Update, every frame while a test runs.
        internal static void Tick()
        {
            for (int i = Tests.Count - 1; i >= 0; i--)
            {
                Test t = Tests[i];
                BotOwner o = t.Bot?.AIData?.BotOwner;
                if (o == null || !Perception.Alive(t.Bot)) { Tests.RemoveAt(i); continue; }
                string name = t.Bot.Profile?.Nickname;
                if (!t.Surrendered)
                {
                    bool prone = t.Bot.IsInPronePose;
                    if (!prone && Time.time - t.Started < GiveUpAfter) { o.BotLay.IsLay = true; continue; }
                    t.Surrendered = true;
                    t.NextLay = Time.time + 1.5f;
                    MercyPlugin.Log.LogInfo($"Debug surrender lying down: {name} gives up {(prone ? "prone" : "standing (he never got down: no room to lie here?)")}");
                    SurrenderRegistry.Surrender(t.Bot, t.By, "debug key: lying down", source: SurrenderSource.DebugKey);
                    if (!SurrenderRegistry.HoldsBot(t.Bot)) { MercyPlugin.Log.LogInfo($"Debug surrender lying down: {name} didn't surrender"); Tests.RemoveAt(i); }
                    continue;
                }
                if (!SurrenderRegistry.HoldsBot(t.Bot) || t.Lays >= ReLays) { Tests.RemoveAt(i); continue; }
                // Laid down again only once he is up, and not straight away (the get-up takes ~1 s).
                if (t.Bot.IsInPronePose) { t.NextLay = UMath.Max(t.NextLay, Time.time + 1.5f); continue; }
                if (Time.time < t.NextLay) continue;
                t.Lays++;
                t.NextLay = Time.time + 1.5f;
                o.BotLay.IsLay = true;
                MercyPlugin.Log.LogInfo($"Debug surrender lying down: {name} laid down again ({t.Lays} of {ReLays})");
            }
        }

        internal static void Clear() => Tests.Clear();
    }
}
