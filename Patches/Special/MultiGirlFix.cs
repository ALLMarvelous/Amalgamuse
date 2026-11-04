using HarmonyLib;
using Il2Cpp;
using Il2CppGameCore.GameObjectLogics.GameObjectControl.MutiGirlController;

namespace Amalgamuse.Patches.Special;

[HarmonyPatch(typeof(MultiGirlActionController), nameof(MultiGirlActionController.ActionMultiHits))]
internal static class MultiGirlActionController_ActionMultiHits_Patch
{
    private static void Postfix(MultiGirlActionController __instance)
    {
        if (ManagerSelection.RinLenManagerActive)
        {
            var girlActionCtrl = GirlActionController.instance;
            if (girlActionCtrl != null && girlActionCtrl.spineActionCtrl != null)
                girlActionCtrl.spineActionCtrl.curActionKey = "char_multihit_start";
        }
    }
}

[HarmonyPatch(typeof(MultiGirlActionController), nameof(MultiGirlActionController.ActionMultiHitEnd))]
internal static class MultiGirlActionController_ActionMultiHitEnd_Patch
{
    private static void Postfix(MultiGirlActionController __instance)
    {
        if (ManagerSelection.RinLenManagerActive)
        {
            var girlActionCtrl = GirlActionController.instance;
            if (girlActionCtrl != null && girlActionCtrl.spineActionCtrl != null)
                girlActionCtrl.spineActionCtrl.curActionKey = "char_multihit_end";
        }
    }
}