using System.Reflection;
using HarmonyLib;
using Il2CppAssets.Scripts.GameCore.Managers;

namespace Amalgamuse.Patches.Special;

[HarmonyPatch(typeof(SkillManager), nameof(SkillManager.CheckIsRinLen))]
internal static class CheckIsRinLen_Patch
{
    private static bool Prefix(ref bool __result)
    {
        if (!ShouldForce()) return true;

        __result = true;
        return false;
    }

    private static bool ShouldForce()
    {
        return ManagerSelection.ShouldForce(ManagerSelection.RinLen) || ManagerSelection.RinLenManagerActive;
    }
}

[HarmonyPatch]
internal static class RinLenDoubleManager_Patch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        return AccessTools.GetDeclaredMethods(typeof(RinLenDoubleManager))
            .Where(m => !m.IsSpecialName && !m.IsConstructor && m.Name != nameof(RinLenDoubleManager.AutoPlay));
    }

    private static void Prefix(out bool __state)
    {
        __state = ManagerSelection.VisualIs(ManagerSelection.RinLen);
        if (__state) Characters.Flag.Enter();
    }

    private static void Postfix(bool __state)
    {
        if (__state) Characters.Flag.Exit();
    }
}