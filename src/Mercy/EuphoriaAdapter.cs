using System;
using System.Reflection;
using EFT;

namespace Mercy
{
    // 1.1.1: Euphoria-Style Ragdolls (amos, sp-mod.com/mod/3237; optional, found by reflection; read from
    // github.com/14amos/EuphoriaStylePhysics at 6ca0fba, 0.22.0). Its knockdowns put a LIVING bot's body
    // into a physics ragdoll ("body animator off") until he gets up:
    //   EuphoriaStylePhysics.Knockdown.IsActive(Player) (internal static): true from the knockdown until
    //   he is handed back (Knockdown.States). Its BigBrain layer "ESP Downed" (priority 150) holds the
    //   brain meanwhile, so our layers already don't run.
    // Forge issue #2 (v1.1.0, the reporter's log): a Scav knocked down gave up while still down; we
    // dropped his gun from a ragdoll hand (it flew off) and posed hands-up arms and a head on physics
    // bones (torso lean 92 deg, head rig unreadable); Euphoria then logged the body moving 0.9 m/s
    // while held and its push-up "thrown" at 7.1 m/s: he couldn't get up. So while Euphoria has him:
    // no surrender starts (Natural gate KnockedDown; other sources refused), and a man knocked down
    // while held counts as lying down (HandsPose.Down: hands down, nothing of ours posed).
    internal static class EuphoriaAdapter
    {
        private static bool _resolved;
        private static Func<Player, bool> _isActive;

        internal static void Prewarm() => Resolve();

        internal static bool Present { get { Resolve(); return _isActive != null; } }

        private static void Resolve()
        {
            if (_resolved) return;
            _resolved = true;
            try
            {
                foreach (Assembly a in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (a.GetName().Name != "EuphoriaStylePhysics") continue;
                    Type t = a.GetType("EuphoriaStylePhysics.Knockdown", false);
                    MethodInfo m = t?.GetMethod("IsActive", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Player) }, null);
                    if (m != null && m.ReturnType == typeof(bool))
                        _isActive = (Func<Player, bool>)Delegate.CreateDelegate(typeof(Func<Player, bool>), m);
                    MercyPlugin.Log.LogInfo(_isActive != null
                        ? "Euphoria-Style Ragdolls found: a knocked-down bot is left to it (no surrender, no pose until he is up)"
                        : "Euphoria-Style Ragdolls found, but its knockdown check (Knockdown.IsActive) isn't there: can't tell when it has a bot down");
                    return;
                }
            }
            catch (Exception e) { MercyPlugin.Log.LogWarning($"Euphoria-Style Ragdolls lookup failed: {e.Message}"); }
        }

        // Euphoria has his body (knocked down, getting up). False without Euphoria.
        internal static bool Down(Player p)
        {
            if (!_resolved) Resolve();
            if (_isActive == null || p == null) return false;
            try { return _isActive(p); } catch { return false; }
        }
    }
}
