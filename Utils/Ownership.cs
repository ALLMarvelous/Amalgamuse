using Il2Cpp;
using Il2CppAssets.Scripts.GameCore.Managers;
using Il2CppAssets.Scripts.Helpers;
using Il2CppAssets.Scripts.PeroTools.Commons;
using Il2CppAssets.Scripts.Utils;
using UnityEngine;

namespace Amalgamuse.Utils;

internal static class Ownership
{
    private const string CharacterType = "character";
    private const string ElfinType = "elfin";
    private const float CacheSeconds = 5f;

    private static readonly Logger logger = new("Ownership");
    private static readonly Dictionary<(string type, int index), (bool owned, float expires)> cache = new();

    private static bool computing;

    internal static bool OwnsCharacter(int index)
    {
        return Owns(CharacterType, index);
    }

    internal static bool OwnsElfin(int index)
    {
        return Owns(ElfinType, index);
    }

    private static bool Owns(string type, int index)
    {
        if (index < 0 || computing) return false;

        var now = Time.realtimeSinceStartup;
        if (cache.TryGetValue((type, index), out var cached) && cached.expires > now) return cached.owned;

        bool owned;
        computing = true;
        try
        {
            owned = Compute(type, index);
        }
        catch (Exception e)
        {
            logger.Msg($"Ownership check for {type} {index} failed: {e.Message}");
            owned = false;
        }
        finally
        {
            computing = false;
        }

        cache[(type, index)] = (owned, now + CacheSeconds);
        return owned;
    }

    private static bool Compute(string type, int index)
    {
        if (Singleton<ItemManager>.instance.TryGetItem(type, index, out var item) && item != null && item.IsUnlock())
            return true;

        if (IAPHelper.FastCheckUnlockCurrentVip() && IAPHelper.IsItemUnlockByVip(index, type))
            return true;

        return type == CharacterType
               && Singleton<TimeLimitedFreeManager>.instance.CheckTimeLimitedFreeInTime(
                   TimeLimitedFreeManager.CharacterType, index);
    }
}