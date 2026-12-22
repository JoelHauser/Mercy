using SPTushonka.Reflection.Patching;
using System.Reflection;
using EFT;
using HarmonyLib;
using UnityEngine;

namespace Mercy
{
    // 2026-12-11 (Joel: "when you team up with a group they talk so much"). An ally's lines come from
    // his own AI (SAIN's squad and contact talk, the game's BotTalk), which talks a lot while a squad
    // walks around together, and every one of them is now in your ears. Every bot line ends in
    // BaseSpeaker.Play (SAIN 4.5.1 PlayerComponent.PlayVoiceLine calls it directly), so the limit
    // sits there, for allies only:
    //   no fight on   one line per ally every QuietGap s, and one per QuietSquadGap s across all allies
    //   in a fight    one line per ally every FightGap s (callouts still come through)
    // A declined line returns null, as when the game itself has no clip: SAIN and BotTalk handle that.
    internal static class AllyTalk
    {
        private const float QuietGap = 40f, QuietSquadGap = 15f, FightGap = 5f;
        private static float _anySpokeAt = -100f;
        internal static int Hushed;

        internal static bool Allowed(BaseSpeaker speaker, EPhraseTrigger trigger)
        {
            AllyState a = null;
            for (int i = 0; i < Allies.List.Count; i++)
            {
                Player b = Allies.List[i].Bot;
                if ((object)b != null && b.Speaker == speaker) { a = Allies.List[i]; break; }
            }
            if (a == null) return true;
            float now = Time.time;
            bool fight = Allies.InFight(a);
            bool ok = fight ? now - a.SpokeAt >= FightGap : now - a.SpokeAt >= QuietGap && now - _anySpokeAt >= QuietSquadGap;
            if (!ok)
            {
                Hushed++;
                if (Settings.VerboseLogs.Value) MercyPlugin.Log.LogInfo($"Ally: {a.Name}: line {trigger} held back ({(fight ? "fight" : "no fight")}, last line {now - a.SpokeAt:0} s ago)");
                return false;
            }
            a.SpokeAt = now;
            _anySpokeAt = now;
            return true;
        }

        internal static void Clear() { _anySpokeAt = -100f; Hushed = 0; }
    }

    internal sealed class AllyTalkPatch : MercyPatch
    {
        protected override MethodBase GetTargetMethod() => AccessTools.DeclaredMethod(typeof(BaseSpeaker), nameof(BaseSpeaker.Play));

        [PatchPrefix]
        private static bool Prefix(BaseSpeaker __instance, EPhraseTrigger trigger, ref TagBank __result)
        {
            if (!Allies.Any) return true;
            try
            {
                if (AllyTalk.Allowed(__instance, trigger)) return true;
                __result = null;
                return false;
            }
            catch { return true; }
        }
    }
}
