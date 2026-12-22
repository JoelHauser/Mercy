using System.Collections.Generic;
using EFT;
using UnityEngine;

namespace Mercy
{
    // 1.1.1 debug: "Test: surrender mid-run key". Reproduces the player's video (SAIN on): a bot that
    // gives up while SAIN is running him keeps the last move input (SAIN's
    // PlayerMovementController.SetTargetMoveDirection: BotMover stopped and paused, Player.Move(dir),
    // sprint). The bot under the crosshair is driven exactly that way, straight ahead, for RunSeconds,
    // then surrenders to you while still running. With "Test: stop leftover movement" on he stops
    // where he gives up ("was still moving when he gave up" in the log); off, he keeps going (the bug).
    // Order Get down (menu or Ctrl+K) while he drifts to see the kneel slide, or its walked-off check.
    internal static class DebugMidRun
    {
        private const float RunSeconds = 1.2f;

        private sealed class Run
        {
            internal Player Bot, By;
            internal float Until;
        }

        private static readonly List<Run> Runs = new List<Run>();

        internal static bool Any => Runs.Count > 0;

        internal static string Start(Player bot, Player me)
        {
            if (!NaturalSurrender.Eligible(bot)) return "not a Scav or PMC, can't surrender";
            if (SurrenderRegistry.HoldsBot(bot)) return "already surrendered (let him go first)";
            for (int i = 0; i < Runs.Count; i++) if (Runs[i].Bot == bot) return "already running";
            BotOwner o = bot.AIData?.BotOwner;
            if (o == null || bot.MovementContext == null) return "has no AI to drive";
            Runs.Add(new Run { Bot = bot, By = me, Until = Time.time + RunSeconds });
            Drive(bot, o);
            return $"runs for {RunSeconds:0.0} s, then gives up mid-run (stop leftover movement {(Settings.StopLeftoverMove.Value ? "on" : "OFF: expect him to keep going")})";
        }

        // Runtime.Update, every frame while a run is pending.
        internal static void Tick()
        {
            for (int i = Runs.Count - 1; i >= 0; i--)
            {
                Run r = Runs[i];
                BotOwner o = r.Bot?.AIData?.BotOwner;
                if (o == null || !Perception.Alive(r.Bot) || SurrenderRegistry.HoldsBot(r.Bot)) { Runs.RemoveAt(i); continue; }
                Drive(r.Bot, o);   // every frame, as SAIN does while its path runs
                if (Time.time < r.Until) continue;
                Runs.RemoveAt(i);
                float speed = 0f;
                try { speed = r.Bot.MovementContext.ActualLinearVelocity; } catch { }
                MercyPlugin.Log.LogInfo($"Debug surrender mid-run: {r.Bot.Profile?.Nickname} gives up at {speed:0.0} m/s (sprint {(r.Bot.IsSprintEnabled ? "on" : "off")}, held input {UMath.Magnitude(r.Bot.InputDirection):0.00})");
                SurrenderRegistry.Surrender(r.Bot, r.By, "debug key: mid-run", source: SurrenderSource.DebugKey);
                if (!SurrenderRegistry.HoldsBot(r.Bot))
                {
                    // Didn't take (mod off?): give him back the way we found him.
                    r.Bot.Move(UMath.Vector2Zero);
                    r.Bot.EnableSprint(false);
                    o.Mover.MovementResume();
                    MercyPlugin.Log.LogInfo($"Debug surrender mid-run: {r.Bot.Profile?.Nickname} didn't surrender; stopped and handed back");
                }
            }
        }

        private static void Drive(Player bot, BotOwner o)
        {
            o.Mover.Stop();
            o.Mover.Pause = true;
            bot.ChangeSpeed(1f);
            if (bot.MovementContext.CanSprint) bot.EnableSprint(true);
            bot.Move(new Vector2(0f, 1f));   // body-local straight ahead (SAIN's FindMoveDirection of his facing)
        }

        internal static void Clear() => Runs.Clear();
    }
}
