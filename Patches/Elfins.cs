using System.Reflection;
using Amalgamuse.Patches.Special;
using Amalgamuse.Utils;
using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.PeroTools.Nice.Events;
using Logger = Amalgamuse.Utils.Logger;

namespace Amalgamuse.Patches;

internal static class Elfins
{
    internal static readonly ScopedFlag BattleFlag = new();

    internal static readonly ScopedFlag HomeFlag = new();

    internal static bool HasVisual(out int elfinId)
    {
        elfinId = Preferences.VisualElfinId;
        return elfinId != -1;
    }
}

[HarmonyPatch(typeof(DBConfigElfin), nameof(DBConfigElfin.GetElfinInfoByIndex))]
internal static class GetElfinInfoByIndex_Patch
{
    private static readonly Logger logger = new("GetElfinInfoByIndex_Patch");

    private static void Prefix(ref int index)
    {
        logger.Msg("accessed! index: " + index);

        if (!Elfins.BattleFlag.IsSet || !Elfins.HasVisual(out var visual)) return;

        if (index == OnFever_Patch.NeonEgg) return;

        index = visual;
    }
}

[HarmonyPatch]
internal static class OnBattleStart_Patch
{
    [HarmonyTargetMethods]
    private static IEnumerable<MethodBase> TargetMethods()
    {
        return typeof(ElfinCreate).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .Where(m => m.Name == "OnBattleStart");
    }

    private static void Prefix()
    {
        Elfins.BattleFlag.Enter();
    }

    private static void Postfix()
    {
        Elfins.BattleFlag.Exit();
    }
}

[HarmonyPatch(typeof(DataHelper), nameof(DataHelper.selectedElfinIndex), MethodType.Getter)]
internal static class SelectedElfinIndexGetter_Patch
{
    private static bool Prefix(ref int __result)
    {
        if (!Elfins.HomeFlag.IsSet || !Elfins.HasVisual(out var visual)) return true;

        __result = visual;
        return false;
    }
}

[HarmonyPatch(typeof(HomeElfinShowControl), nameof(HomeElfinShowControl.OnEnable))]
internal static class HomeElfinShowControl_Patch
{
    private static void Prefix()
    {
        Elfins.HomeFlag.Enter();
    }

    private static void Postfix()
    {
        Elfins.HomeFlag.Exit();
    }
}

[HarmonyPatch(typeof(OnActivate), nameof(OnActivate.OnEnable))]
internal static class OnActivate_Patch
{
    private static void Prefix(OnActivate __instance, out bool __state)
    {
        __state = __instance.name == "ElfinShow";
        if (__state) Elfins.HomeFlag.Enter();
    }

    private static void Postfix(bool __state)
    {
        if (__state) Elfins.HomeFlag.Exit();
    }
}