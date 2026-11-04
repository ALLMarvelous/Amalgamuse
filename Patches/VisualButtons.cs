using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.PeroTools.GeneralLocalization;
using Il2CppAssets.Scripts.PeroTools.UI;
using Il2CppAssets.Scripts.UI.Panels.PnlRole;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NiceEvent = Il2CppAssets.Scripts.PeroTools.Nice.Events.Event;
using Logger = Amalgamuse.Utils.Logger;
using Object = UnityEngine.Object;

namespace Amalgamuse.Patches;

internal static class VisualButtons
{
    private const string ButtonName = "BtnAmalgamuseVisual";
    private const float Spacing = 20f;
    private const float ExtraWidth = 40f;
    private const float TextPadding = 16f;

    private static readonly Logger logger = new("VisualButtons");

    private static GameObject? roleButton;
    private static GameObject? elfinButton;

    private static readonly List<(RectTransform description, RectTransform button)> narrowedDescriptions = new();

    private static int roleShown = -1;
    private static int elfinShown = -1;

    private static readonly Dictionary<string, (string apply, string inUse)> Labels = new()
    {
        ["English"] = ("SET VISUAL", "VISUAL IN USE"),
        ["ChineseS"] = ("设为外观", "外观使用中"),
        ["ChineseT"] = ("設為外觀", "外觀使用中"),
        ["Japanese"] = ("見た目に設定", "見た目使用中"),
        ["Korean"] = ("외형으로 설정", "외형 사용 중")
    };

    private static (string apply, string inUse) CurrentLabels()
    {
        try
        {
            if (Labels.TryGetValue(DataHelper.userLanguage ?? "", out var labels)) return labels;
        }
        catch
        {
            /* fall through to English */
        }

        return Labels["English"];
    }

    private static bool IsOwned(BtnApply.ButtonState state)
    {
        return state is not (BtnApply.ButtonState.CharacterFreeLocked or BtnApply.ButtonState.CharacterPurchasedLocked);
    }

    private static GameObject? Create(Component panel, Action onClick)
    {
        var apply = panel.GetComponent<BtnApply>();
        var original = apply?.btnApply;
        if (original == null)
        {
            logger.Warning($"No apply button found on {panel.name}.");
            return null;
        }

        var parent = original.transform.parent;
        var existing = parent.Find(ButtonName);
        if (existing != null) return existing.gameObject;

        var holder = new GameObject("AmalgamuseCloneHolder");
        holder.SetActive(false);
        var clone = Object.Instantiate(original.gameObject, holder.transform);
        clone.name = ButtonName;

        foreach (var niceEvent in clone.GetComponentsInChildren<NiceEvent>(true))
            Object.DestroyImmediate(niceEvent);
        foreach (var trigger in clone.GetComponentsInChildren<EventTrigger>(true))
            Object.DestroyImmediate(trigger);
        foreach (var binding in clone.GetComponentsInChildren<InputKeyBinding>(true))
            Object.DestroyImmediate(binding);
        foreach (var localization in clone.GetComponentsInChildren<Localization>(true))
            Object.DestroyImmediate(localization);

        clone.transform.SetParent(parent, false);
        Object.Destroy(holder);

        var button = clone.GetComponent<Button>();
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener((UnityAction)onClick);

        if (clone.GetComponent<CanvasGroup>() == null) clone.AddComponent<CanvasGroup>();

        var originalRect = original.GetComponent<RectTransform>();
        var cloneRect = clone.GetComponent<RectTransform>();
        var visible = original.transform.Find("ImgApply")?.GetComponent<RectTransform>();
        var visibleWidth = visible != null ? visible.rect.width : originalRect.rect.width;
        var shift = visibleWidth + Spacing;
        cloneRect.anchoredPosition = originalRect.anchoredPosition - new Vector2(shift, 0);

        foreach (var state in new[] { "ImgApply", "ImgInUse" })
        {
            var rect = clone.transform.Find(state)?.GetComponent<RectTransform>();
            if (rect != null) rect.sizeDelta += new Vector2(ExtraWidth, 0);
        }

        var description = parent.Find("Description")?.GetComponent<RectTransform>();
        var cloneVisible = clone.transform.Find("ImgApply")?.GetComponent<RectTransform>() ?? cloneRect;
        if (description != null)
        {
            narrowedDescriptions.RemoveAll(entry =>
                entry.description == null || entry.description.Pointer == description.Pointer);
            narrowedDescriptions.Add((description, cloneVisible));
            EnforceLayout();
        }

        logger.Msg($"Created visual button on {panel.name}");
        return clone;
    }

    internal static void EnforceLayout()
    {
        for (var i = narrowedDescriptions.Count - 1; i >= 0; i--)
        {
            var (description, button) = narrowedDescriptions[i];
            if (description == null || button == null)
            {
                narrowedDescriptions.RemoveAt(i);
                continue;
            }

            if (!description.gameObject.activeInHierarchy) continue;

            var space = description.parent;
            var descriptionLeft = space
                .InverseTransformPoint(description.TransformPoint(new Vector3(description.rect.xMin, 0, 0))).x;
            var buttonLeft = space.InverseTransformPoint(button.TransformPoint(new Vector3(button.rect.xMin, 0, 0))).x;
            var width = buttonLeft - Spacing - descriptionLeft;

            if (width > 0 && Mathf.Abs(description.rect.width - width) > 0.5f)
                description.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        }
    }

    private static void SetState(GameObject? button, Button original, bool owned, bool inUse)
    {
        if (button == null) return;

        var (applyLabel, inUseLabel) = CurrentLabels();
        var reference = original.transform.Find("ImgApply/TxtApply")?.GetComponent<Text>()
                        ?? original.GetComponentInChildren<Text>(true);
        var root = button.transform;

        for (var i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i);
            switch (child.name)
            {
                case "ImgApply":
                    child.gameObject.SetActive(!inUse);
                    SetTexts(child, applyLabel, reference);
                    break;
                case "ImgInUse":
                    child.gameObject.SetActive(inUse);
                    SetTexts(child, inUseLabel, reference);
                    break;
                case "ImgSelect":
                    break;
                default:
                    child.gameObject.SetActive(false);
                    break;
            }
        }

        button.GetComponent<Button>().interactable = owned;
        var group = button.GetComponent<CanvasGroup>();
        if (group != null) group.alpha = owned ? 1f : 0.4f;
    }

    private static void SetTexts(Transform root, string label, Text? reference)
    {
        var size = 0;
        if (reference != null)
        {
            size = reference.resizeTextForBestFit ? reference.cachedTextGenerator.fontSizeUsedForBestFit : 0;
            if (size <= 0) size = reference.fontSize;
        }

        foreach (var text in root.GetComponentsInChildren<Text>(true))
        {
            text.text = label;
            text.resizeTextForBestFit = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;

            if (reference != null)
            {
                text.font = reference.font;
                text.fontStyle = reference.fontStyle;
                text.fontSize = size;
            }

            var available = text.rectTransform.rect.width - TextPadding * 2;
            var preferred = text.preferredWidth;
            if (preferred > available && preferred > 0)
                text.fontSize = Math.Max(10, (int)(text.fontSize * available / preferred));
        }
    }

    internal static void RefreshRole(PnlRole panel)
    {
        if (!Preferences.IsInitialized) return;

        if (roleButton == null) roleButton = Create(panel, OnRoleClicked);
        if (roleButton == null) return;

        var info = panel.m_CurrentCharacterInfo;
        if (info == null) return;

        roleShown = info.listIndex;
        var visual = Preferences.CharacterId;
        var inUse = visual == roleShown || (visual == -1 && roleShown == DataHelper.selectedRoleIndex);

        SetState(roleButton, panel.GetComponent<BtnApply>().btnApply, IsOwned(panel.m_CurrentButtonState), inUse);
        roleButton.SetActive(true);
    }

    private static void OnRoleClicked()
    {
        if (!Preferences.IsInitialized || roleShown < 0) return;

        var inUse = Preferences.CharacterId == roleShown
                    || (Preferences.CharacterId == -1 && roleShown == DataHelper.selectedRoleIndex);

        Preferences.CharacterId = inUse || roleShown == DataHelper.selectedRoleIndex ? -1 : roleShown;

        var panel = Object.FindObjectOfType<PnlRole>();
        if (panel != null) RefreshRole(panel);
    }

    internal static void RefreshElfin(PnlElfin panel)
    {
        if (!Preferences.IsInitialized) return;

        if (elfinButton == null) elfinButton = Create(panel, OnElfinClicked);
        if (elfinButton == null) return;

        var config = panel.m_ConfigElfin;
        if (config == null) return;

        var order = PnlElfin.GetElfinOrderByCellIndex(panel.m_CurCellIndex);
        var info = config.GetElfinInfoByOrder(order);
        if (info == null)
        {
            elfinButton.SetActive(false);
            return;
        }

        elfinShown = info.listIndex;
        var visual = Preferences.ElfinId;
        var inUse = visual == elfinShown || (visual == -1 && elfinShown == DataHelper.selectedElfinIndex);

        SetState(elfinButton, panel.GetComponent<BtnApply>().btnApply, IsOwned(panel.m_CurrentButtonState), inUse);
        elfinButton.SetActive(true);
    }

    private static void OnElfinClicked()
    {
        if (!Preferences.IsInitialized || elfinShown < 0) return;

        var inUse = Preferences.ElfinId == elfinShown
                    || (Preferences.ElfinId == -1 && elfinShown == DataHelper.selectedElfinIndex);

        Preferences.ElfinId = inUse || elfinShown == DataHelper.selectedElfinIndex ? -1 : elfinShown;

        var panel = Object.FindObjectOfType<PnlElfin>();
        if (panel != null) RefreshElfin(panel);
    }
}

[HarmonyPatch]
internal static class PnlRole_VisualButton_Patch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        return new[]
        {
            nameof(PnlRole.OnEnable),
            nameof(PnlRole.OnFsvIndexChanged),
            nameof(PnlRole.OnApplyClicked),
            nameof(PnlRole.RefreshAfterPurchased)
        }.Select(name => (MethodBase)AccessTools.Method(typeof(PnlRole), name));
    }

    private static void Postfix(PnlRole __instance)
    {
        VisualButtons.RefreshRole(__instance);
    }
}

[HarmonyPatch]
internal static class PnlElfin_VisualButton_Patch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        return new[]
        {
            nameof(PnlElfin.OnEnable),
            nameof(PnlElfin.OnFsvIndexChanged),
            nameof(PnlElfin.OnApplyClicked)
        }.Select(name => (MethodBase)AccessTools.Method(typeof(PnlElfin), name));
    }

    private static void Postfix(PnlElfin __instance)
    {
        VisualButtons.RefreshElfin(__instance);
    }
}