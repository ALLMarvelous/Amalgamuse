using System.Reflection;
using Amalgamuse.Patches.Special;
using Amalgamuse.Utils;
using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.PeroTools.Commons;
using Il2CppAssets.Scripts.PeroTools.Nice.Datas;
using Il2CppAssets.Scripts.PeroTools.Nice.Events;
using Il2CppAssets.Scripts.PeroTools.Nice.Interface;
using Il2CppAssets.Scripts.UI.Specials;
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

    internal static bool TrySwapInVisual(out int original)
    {
        original = -1;
        if (!HasVisual(out var visual)) return false;

        var variable = SelectedElfinVariable;
        original = variable.GetResult<int>();
        variable.SetResult(visual);
        return true;
    }

    internal static void RestoreSelected(int original)
    {
        SelectedElfinVariable.SetResult(original);
    }

    private static IVariable SelectedElfinVariable => Singleton<DataManager>.instance["Account"]["SelectedElfinIndex"];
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
    private static void Prefix(OnActivate __instance, out (bool isElfinShow, bool swapped, int original) __state)
    {
        var isElfinShow = __instance.name == "ElfinShow";
        var original = -1;
        var swapped = isElfinShow && Elfins.TrySwapInVisual(out original);
        __state = (isElfinShow, swapped, original);

        if (isElfinShow) Elfins.HomeFlag.Enter();
    }

    private static void Postfix((bool isElfinShow, bool swapped, int original) __state)
    {
        if (__state.isElfinShow) Elfins.HomeFlag.Exit();
        if (__state.swapped) Elfins.RestoreSelected(__state.original);
    }
}

[HarmonyPatch(typeof(DesElfinIfLessThanZero), nameof(DesElfinIfLessThanZero.OnEnable))]
internal static class DesElfinIfLessThanZero_Patch
{
    private static void Prefix(out (bool swapped, int original) __state)
    {
        var swapped = Elfins.TrySwapInVisual(out var original);
        __state = (swapped, original);
    }

    private static void Postfix((bool swapped, int original) __state)
    {
        if (__state.swapped) Elfins.RestoreSelected(__state.original);
    }
}
