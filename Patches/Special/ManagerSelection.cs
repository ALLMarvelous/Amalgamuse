using System.Reflection;
using HarmonyLib;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.GameCore.Managers;
using Il2CppFormulaBase;
using UnityEngine;
using Logger = Amalgamuse.Utils.Logger;

namespace Amalgamuse.Patches.Special;

internal static class ManagerSelection
{
    internal const int RinLen = 26;
    internal const int RacerRin = 27;

    private static bool inSelection;
    private static int selectionFrame = -1;

    internal static bool RinLenManagerActive { get; private set; }

    internal static bool ReplacedManager { get; private set; }

    private static bool IsSelecting => inSelection && selectionFrame == Time.frameCount;

    internal static bool VisualIs(int characterId)
    {
        return Preferences.VisualCharacterId == characterId;
    }

    internal static bool ShouldForce(int visualId)
    {
        if (!IsSelecting || !VisualIs(visualId) || HasGameplayManager()) return false;

        if (GlobalDataBase.s_DbBattleStage.selectedRole != visualId) ReplacedManager = true;
        return true;
    }

    private static bool HasGameplayManager()
    {
        return SkillManager.CheckIsWisadel(false)
               || SkillManager.CheckIsBloodHeir()
               || SkillManager.CheckIsThief(false)
               || (!DancerFeverHook_Patch.Available && SkillManager.CheckIsDancerMarija(false));
    }

    internal static void Begin()
    {
        inSelection = true;
        selectionFrame = Time.frameCount;
        RinLenManagerActive = false;
        ReplacedManager = false;
    }

    internal static void End()
    {
        inSelection = false;
        RinLenManagerActive = GlobalManagers.s_GirlManager?.TryCast<RinLenDoubleManager>() != null;
    }
}

[HarmonyPatch(typeof(GlobalManagers), nameof(GlobalManagers.AwakeInit))]
internal static class GlobalManagersAwakeInit_Patch
{
    private static void Prefix()
    {
        ManagerSelection.Begin();
    }

    private static void Postfix()
    {
        ManagerSelection.End();
    }
}

[HarmonyPatch]
internal static class DancerFeverHook_Patch
{
    private static readonly Logger logger = new("DancerFeverHook");

    internal static bool Available { get; private set; }

    private static MethodBase? Target()
    {
        return typeof(StageBattleComponent)
            .GetMethods(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .SingleOrDefault(m => m.Name.StartsWith("_GameStart_b__") && m.GetParameters().Length == 0);
    }

    private static bool Prepare()
    {
        Available = Target() != null;
        if (!Available)
            logger.Warning(
                "GameStart callback not found; Rin & Len / Racer Rin visuals stay off for Mechanical Ballerina.");
        return Available;
    }

    private static MethodBase TargetMethod()
    {
        return Target()!;
    }

    private static void Postfix()
    {
        if (ManagerSelection.ReplacedManager && SkillManager.CheckIsDancerMarija(false))
            SkillManager.DancerAutoFeverStart();
    }
}