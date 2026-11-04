using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.GameCore.Managers;
using Logger = Amalgamuse.Utils.Logger;
using Object = UnityEngine.Object;

namespace Amalgamuse.Patches.Special;

[HarmonyPatch(typeof(NeonEggIncubationHandle), nameof(NeonEggIncubationHandle.OnFever))]
internal static class OnFever_Patch
{
    internal const int NeonEgg = 10;
    private const int DefaultEgg = 3;

    private static readonly Logger logger = new("NeonEgg");

    private static readonly Random cosmeticRandom = new();

    private static bool Prefix(NeonEggIncubationHandle __instance)
    {
        if (!Preferences.IsInitialized) return true;

        var equipped = GlobalDataBase.s_DbBattleStage.selectedElfin == NeonEgg;
        var display = Preferences.EggId switch
        {
            0 => __instance.r6,
            1 => __instance.saya,
            2 => __instance.lin,
            _ => null
        };

        if (equipped)
        {
            if (display != null)
            {
                __instance.r6 = display;
                __instance.saya = display;
                __instance.lin = display;
            }

            return true;
        }

        if (SkillManager.CheckIsWisadel(false)) return false;

        display ??= cosmeticRandom.Next(3) switch
        {
            0 => __instance.r6,
            1 => __instance.saya,
            _ => __instance.lin
        };

        if (display != null)
        {
            Object.Instantiate(display, __instance.transform.parent);
            Object.Destroy(__instance.gameObject);
            logger.Msg("Cosmetic hatch for visual-only Neon Egg");
        }

        return false;
    }
}