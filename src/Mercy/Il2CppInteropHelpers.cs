global using HitAction = Il2CppSystem.Action<EFT.Ballistics.DamageInfo, EBodyPart, float>;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace Mercy
{
    // SPT 5.0 (IL2CPP). Game events take IL2CPP delegates: a managed one is converted once and that
    // same object is kept, so the unsubscribe removes what the subscribe added.
    internal static class GameHook
    {
        internal static HitAction Hit(System.Action<EFT.Ballistics.DamageInfo, EBodyPart, float> a) => a;
        internal static EFT.OnPlayerDeadOrUnspawn Gone(System.Action<EFT.Player> a) => a;
    }

    internal static class Il2CppHelpers
    {
        // The same game object. Two managed wrappers can stand for one object, so a reference
        // comparison ((object)a == b, or == between interfaces) can say no; the pointers don't.
        internal static bool Same(object a, object b)
        {
            if (ReferenceEquals(a, b)) return true;
            return a is Il2CppObjectBase x && b is Il2CppObjectBase y && x.Pointer == y.Pointer;
        }

        internal static void Clear(Il2CppReferenceArray<UnityEngine.Collider> hits, int n)
        {
            for (int i = 0; i < n; i++) hits[i] = null;
        }

        // BotsGroup.Member(i) returns the IBotOwner interface on 1.3.5.
        internal static EFT.BotOwner BotAt(this BotsGroup g, int i) => g.Member(i)?.TryCast<EFT.BotOwner>();

        // His equipment as the one place ItemManipulator may put an item.
        internal static Il2CppSystem.Collections.Generic.IEnumerable<CompoundItem> EquipmentTargets(InventoryController ic)
        {
            var l = new Il2CppSystem.Collections.Generic.List<CompoundItem>(1);
            l.Add(ic.Inventory.Equipment);
            return l.Cast<Il2CppSystem.Collections.Generic.IEnumerable<CompoundItem>>();
        }
    }
}
