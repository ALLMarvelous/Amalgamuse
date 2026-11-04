using HarmonyLib;
using Il2CppAssets.Scripts.GameCore.HostComponent;
using Il2CppAssets.Scripts.GameCore.Managers;
using Il2CppAssets.Scripts.PeroTools.Commons;
using Il2CppFormulaBase;
using Il2CppGameCore.GameObjectLogics.GameObjectManager;
using Il2CppSpine.Unity;
using Logger = Amalgamuse.Utils.Logger;

namespace Amalgamuse.Patches.Special;

[HarmonyPatch(typeof(SkillManager), nameof(SkillManager.CheckIsRacerRin))]
internal static class CheckIsRacerRin_Patch
{
    private static bool Prefix(ref bool __result)
    {
        if (!ManagerSelection.ShouldForce(ManagerSelection.RacerRin)) return true;

        __result = true;
        return false;
    }
}

internal static class RacerSkinLayer
{
    private const string Normal = "Normal";
    private const string Mad = "Mad";

    private static readonly Logger logger = new("RacerSkinLayer");

    private static SkeletonAnimation? main;
    private static SkeletonAnimation? ghost;
    private static string? applied;

    internal static void OnGirlCreated(AbstractGirlManager manager)
    {
        main = ghost = null;
        applied = null;

        if (!ManagerSelection.VisualIs(ManagerSelection.RacerRin)) return;
        if (manager.TryCast<RacerRinGirlManager>() != null || manager.TryCast<RinLenDoubleManager>() != null) return;

        main = manager.girl != null ? manager.girl.GetComponentInChildren<SkeletonAnimation>(true) : null;
        ghost = manager.girlGhost != null ? manager.girlGhost.GetComponentInChildren<SkeletonAnimation>(true) : null;
        if (main != null) Apply(Normal);
    }

    internal static void Update()
    {
        if (main == null) return;

        try
        {
            var battle = Singleton<StageBattleComponent>.instance;
            var attributes = BattleRoleAttributeComponent.instance;
            if (battle == null || !battle.isInGame || attributes == null) return;

            var mad = SkillManager.isRacerKeepMad || attributes.m_Hp <= SkillManager.racer_rin_skill_hp;
            Apply(mad ? Mad : Normal);
        }
        catch (Exception e)
        {
            logger.Warning("Disabling Racer Rin skin swap: " + e.Message);
            main = ghost = null;
        }
    }

    private static void Apply(string skin)
    {
        if (applied == skin) return;
        applied = skin;

        SetSkin(main, skin);
        SetSkin(ghost, skin);
    }

    private static void SetSkin(SkeletonAnimation? animation, string skin)
    {
        if (animation == null || animation.skeleton == null) return;

        animation.initialSkinName = skin;
        animation.skeleton.SetSkin(skin);
        animation.skeleton.SetBonesToSetupPose();
        animation.AnimationState?.Apply(animation.skeleton);
    }
}

[HarmonyPatch(typeof(AbstractGirlManager), nameof(AbstractGirlManager.InstanceGirl))]
internal static class RacerSkinLayer_InstanceGirl_Patch
{
    private static void Postfix(AbstractGirlManager __instance)
    {
        RacerSkinLayer.OnGirlCreated(__instance);
    }
}