using Amalgamuse.Patches.Special;
using Amalgamuse.Utils;
using HarmonyLib;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.GameCore.Managers;
using Il2CppAssets.Scripts.UI;
using Il2CppAssets.Scripts.UI.GameMain;

namespace Amalgamuse.Patches;

internal static class Characters
{
    internal static readonly ScopedFlag Flag = new();

    internal static bool ShouldOverride(out int charId)
    {
        charId = Flag.IsSet ? Preferences.VisualCharacterId : -1;
        return charId != -1;
    }

    internal static bool IsTargetVoice(VoiceType type)
    {
        return type is VoiceType.Hurt or VoiceType.EmptyHit or VoiceType.Victory or VoiceType.Fail or VoiceType.Start;
    }
}

[HarmonyPatch(typeof(DBConfigCharacter), nameof(DBConfigCharacter.GetCharacterInfoByIndex))]
internal static class GetCharacterInfoByIndex_Patch
{
    private static readonly Logger logger = new("GetCharacterInfoByIndex_Patch");

    private static void Prefix(ref int index)
    {
        logger.Msg("accessed! index: " + index);

        if (Characters.ShouldOverride(out var overrideId))
            index = overrideId;
    }
}

[HarmonyPatch(typeof(DBUi), nameof(DBUi.GetSkinIndex))]
internal static class GetSkinIndex_Patch
{
    private static void Prefix(ref int roleIndex)
    {
        if (Characters.ShouldOverride(out var overrideId))
            roleIndex = overrideId;
    }
}

[HarmonyPatch(typeof(CharCreate), nameof(CharCreate.OnEnable))]
internal static class CharCreate_Patch
{
    private static void Prefix()
    {
        Characters.Flag.Enter();
    }

    private static void Postfix()
    {
        Characters.Flag.Exit();
    }
}

[HarmonyPatch(typeof(MuseShow), nameof(MuseShow.OnEnable))]
internal static class MuseShow_Patch
{
    private static void Prefix()
    {
        Characters.Flag.Enter();
    }

    private static void Postfix()
    {
        Characters.Flag.Exit();
    }
}

[HarmonyPatch(typeof(AbstractGirlManager), nameof(AbstractGirlManager.InstanceGirl))]
internal static class InstanceGirl_Patch
{
    private static void Prefix(out bool __state)
    {
        __state = !ManagerSelection.VisualIs(ManagerSelection.RinLen);
        if (__state) Characters.Flag.Enter();
    }

    private static void Postfix(bool __state)
    {
        if (__state) Characters.Flag.Exit();
    }
}

[HarmonyPatch(typeof(VoiceSetting), nameof(VoiceSetting.GetVoice))]
internal static class GetVoice_Patch
{
    private static void Prefix(VoiceType type, ref int index)
    {
        if (!Characters.IsTargetVoice(type)) return;

        var visual = Preferences.VisualCharacterId;
        if (visual != -1) index = visual;
    }
}

[HarmonyPatch(typeof(VoiceSetting), nameof(VoiceSetting.GetVoiceConfig))]
internal static class GetVoiceConfig_Patch
{
    private static void Prefix(VoiceType type, ref int index)
    {
        if (!Characters.IsTargetVoice(type)) return;

        var visual = Preferences.VisualCharacterId;
        if (visual != -1) index = visual;
    }
}

[HarmonyPatch(typeof(DBConfigCharacter), nameof(DBConfigCharacter.GetCharacterInfoByOrder))]
internal static class GetCharacterInfoByOrder_Patch
{
    private static readonly Logger logger = new("GetCharacterInfoByOrder_Patch");

    private static void Postfix(int order, CharacterInfo __result)
    {
        logger.Msg($"order {order}: {__result.listIndex}");
    }
}