using System.Reflection;
using HarmonyLib;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.GameCore.Managers;
using Il2CppAssets.Scripts.PeroTools.Commons;
using Il2CppFormulaBase;
using UnityEngine;
using Logger = Amalgamuse.Utils.Logger;

namespace Amalgamuse.Patches.Special;

internal static class SleepyEffect
{
    private const int SleepwalkerRin = 2;
    private const string PrefabName = "ParSleepySkill";

    private static readonly Logger logger = new("SleepyEffect");
    private static GameObject? effect;

    private static bool ShouldShow()
    {
        return Preferences.IsInitialized
               && Preferences.SleepyEffect
               && Preferences.VisualCharacterId is not (-1 or SleepwalkerRin)
               && DataHelper.selectedRoleIndex == SleepwalkerRin;
    }

    private static bool ShouldHideBuiltIn()
    {
        return Preferences.IsInitialized
               && Preferences.VisualCharacterId == SleepwalkerRin
               && DataHelper.selectedRoleIndex != SleepwalkerRin;
    }

    internal static void OnGirlCreated(AbstractGirlManager manager)
    {
        var girl = manager.girl;
        if (girl == null) return;

        if (ShouldHideBuiltIn()) HideBuiltIn(girl);
        else if (ShouldShow()) Attach(girl);
    }

    private static void HideBuiltIn(GameObject girl)
    {
        foreach (var child in girl.GetComponentsInChildren<Transform>(true))
        {
            if (child.name != PrefabName) continue;

            child.gameObject.SetActive(false);
            logger.Msg("Hid built-in sleepy effect on " + girl.name);
        }
    }

    private static void Attach(GameObject girl)
    {
        if (effect != null && effect.transform.parent == girl.transform) return;

        var vfx = Singleton<StageBattleComponent>.instance.CreatePrefabAndCache(PrefabName);
        if (vfx == null)
        {
            logger.Warning($"Could not create {PrefabName}.");
            return;
        }

        var offset = vfx.transform.position;
        vfx.transform.SetParent(girl.transform);
        vfx.transform.localPosition = offset;
        vfx.SetActive(true);

        effect = vfx;
        logger.Msg("Attached sleepy effect to " + girl.name);
    }
}

[HarmonyPatch]
internal static class SleepyEffect_InstanceGirl_Patch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(AbstractGirlManager), nameof(AbstractGirlManager.InstanceGirl));
        yield return AccessTools.Method(typeof(RinLenDoubleManager), nameof(RinLenDoubleManager.InstanceGirl));
    }

    private static void Postfix(AbstractGirlManager __instance)
    {
        SleepyEffect.OnGirlCreated(__instance);
    }
}