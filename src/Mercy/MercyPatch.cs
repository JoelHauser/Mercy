using System;
using System.Collections.Generic;
using System.Reflection;
using SPTushonka.Reflection.Patching;

namespace Mercy
{
    // SPT 5.0: every patch goes through SPT's ModulePatch (analyzer rule SPT0014: SPT will disable
    // mods that patch with [HarmonyPatch], PatchAll or harmony.Patch). All share Mercy's Harmony id.
    // One failing patch is logged and skipped; the rest go on.
    internal abstract class MercyPatch : ModulePatch
    {
        private static readonly List<MercyPatch> Active = new List<MercyPatch>();

        protected MercyPatch() : base(MercyPlugin.PluginGuid) { }

        // Listed by hand so SPT's analyzer sees each one enabled (SPT0013).
        internal static void EnableAll()
        {
            int failed = 0;
            On(new ArmPosePatch(), ref failed);
            On(new ArmBatchQueuedPatch(), ref failed);
            On(new ArmBatchAppliedPatch(), ref failed);
            On(new TiltPatch(), ref failed);
            On(new HeadFreeLookPatch(), ref failed);
            On(new InputCollectedPatch(), ref failed);
            On(new InputFixedPatch(), ref failed);
            On(new GoalEnemyPatch(), ref failed);
            On(new ShootDataPatch(), ref failed);
            On(new TriggerPatch(), ref failed);
            On(new SayPatch(), ref failed);
            On(new ShotPatch(), ref failed);
            On(new UnderFirePatch(), ref failed);
            On(new HaveBulletsPatch(), ref failed);
            On(new TryReloadPatch(), ref failed);
            On(new LookFromDeadGunPatch(), ref failed);
#if ALLIES
            On(new AllyTalkPatch(), ref failed);
#endif
            if (failed > 0) MercyPlugin.Log.LogError($"{failed} patch(es) failed: see above");
        }

        private static void On(MercyPatch patch, ref int failed)
        {
            if (!patch.TryEnable()) failed++;
        }

        internal bool TryEnable()
        {
            try
            {
                Enable();
                Active.Add(this);
                return true;
            }
            catch (Exception e)
            {
                MercyPlugin.Log.LogError($"Patch {GetType().Name} failed, skipped: {e.InnerException?.Message ?? e.Message}");
                return false;
            }
        }

        internal static void DisableAll()
        {
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                try { Active[i].Disable(); }
                catch (Exception e) { MercyPlugin.Log.LogWarning($"Patch {Active[i].GetType().Name} couldn't be taken off: {e.InnerException?.Message ?? e.Message}"); }
            }
            Active.Clear();
        }
    }

    // A patch whose target is found at run time (another mod's method).
    internal abstract class MercyTargetPatch : MercyPatch
    {
        private readonly MethodBase _target;
        protected MercyTargetPatch(MethodBase target) { _target = target; }
        protected override MethodBase GetTargetMethod() => _target;
    }
}
