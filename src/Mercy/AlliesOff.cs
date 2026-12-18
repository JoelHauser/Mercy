#if !ALLIES
using System.Collections.Generic;
using EFT;
using UnityEngine;

namespace Mercy
{
    // Joel 2026-12-11: the friendly squads and allies ship in a later update. A build without
    // -p:Allies=true leaves Allies.cs and AllyTalk.cs out (Mercy.csproj) and compiles this instead:
    // nobody ever becomes an ally, so the ally menu, layer and voice cap never run. The call sites
    // stay as they are, so turning the switch on later changes nothing else.
    internal enum AllyOrder { Follow, Hold, GoHere, Split, Point }

    internal sealed class AllyState
    {
        internal Player Bot = null, Friend = null;
        internal string Name = "";
        internal AllyOrder Order = AllyOrder.Follow;
        internal string Doing = "";
    }

    internal static class Allies
    {
        internal static bool Any => false;
        internal static bool TryGet(Player p, out AllyState a) { a = null; return false; }
        internal static bool Is(Player p) => false;
        internal static void Join(Player bot, Player friend, int squad, string why) { }
        internal static void OnHandBack(Player p) { }
        internal static void Tick() { }
        internal static bool InFight(AllyState a) => false;
        internal static bool ForgivesHit(Player victim, Player shooter, float damage) => false;
        internal static void DebugBetray(Player me) { }
        internal static AllyState LookedAt(Player me, float range) => null;
        internal static int InEarshot(Player me) => 0;
        internal static void Group(Player me, AllyState anchor, List<AllyState> into) => into.Clear();
        internal static void Give(List<AllyState> group, OrderKind k, Player me, Vector3 spot) { }
        internal static void Clear() { }
        internal static void RegisterLayers(List<string> brains, int priority) { }
    }
}
#endif
