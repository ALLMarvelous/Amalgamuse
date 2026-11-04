using Amalgamuse.Patches;
using Amalgamuse.Patches.Special;
using Amalgamuse.Utils;
using Il2CppAssets.Scripts.Database;
using Il2CppAssets.Scripts.PeroTools.Commons;
using Il2CppAssets.Scripts.PeroTools.Managers;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
using Logger = Amalgamuse.Utils.Logger;

namespace Amalgamuse;

public class Interface : MonoBehaviour
{
    private static readonly string[] TabNames = { "Character", "Elfin", "Neon Egg" };
    private static readonly string[] EggNames = { "R6", "Saya", "Lin", "Default" };

    private static readonly Logger logger = new("Interface");

    private readonly List<(int id, string name, bool owned)> characterEntries = new();
    private readonly List<(int id, string name, bool owned)> elfinEntries = new();
    private Tab currentTab = Tab.Character;
    private Vector2 scroll = Vector2.zero;

    private int selectedCharacter = -1;
    private int selectedEgg = 3;
    private int selectedElfin = -1;

    private bool showMenu;
    private bool sleepyEffect = true;
    private Rect windowRect = new(20, 20, 320, 480);

    public Interface(IntPtr ptr) : base(ptr)
    {
    }

    private void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.F6)) return;

        showMenu = !showMenu;
        if (!showMenu || !Preferences.IsInitialized) return;

        selectedCharacter = Preferences.CharacterId;
        selectedElfin = Preferences.ElfinId;
        selectedEgg = Preferences.EggId;
        sleepyEffect = Preferences.SleepyEffect;
        RebuildEntries();
    }

    private void LateUpdate()
    {
        VisualButtons.EnforceLayout();
        RacerSkinLayer.Update();
    }

    private void OnGUI()
    {
        if (!showMenu) return;
        windowRect = GUI.Window(8675309, windowRect, (GUI.WindowFunction)DrawWindow, "Amalgamuse Settings");
    }

    [HideFromIl2Cpp]
    private void RebuildEntries()
    {
        characterEntries.Clear();
        elfinEntries.Clear();

        try
        {
            var config = Singleton<ConfigManager>.instance;

            var characterConfig = config.GetConfigObject<DBConfigCharacter>();
            var localCharacters = characterConfig.GetLocal();
            foreach (var info in characterConfig.GetAllDatas())
            {
                var id = info.listIndex;
                var local = localCharacters.GetInfoByIndex(id);
                var name = local is null ? $"Character {id}" : $"{local.cosName} {local.characterName}".Trim();
                characterEntries.Add((id, name, Ownership.OwnsCharacter(id)));
            }

            var elfinConfig = config.GetConfigObject<DBConfigElfin>();
            var localElfins = elfinConfig.GetLocal();
            foreach (var info in elfinConfig.GetAllDatas())
            {
                var id = info.listIndex;
                var local = localElfins.GetInfoByIndex(id);
                var name = local is null || string.IsNullOrEmpty(local.name) ? $"Elfin {id}" : local.name;
                elfinEntries.Add((id, name, Ownership.OwnsElfin(id)));
            }

            characterEntries.Sort((a, b) => a.id.CompareTo(b.id));
            elfinEntries.Sort((a, b) => a.id.CompareTo(b.id));
        }
        catch (Exception e)
        {
            logger.Error("Failed to build character/elfin lists: " + e);
        }
    }

    private void DrawWindow(int windowID)
    {
        GUILayout.BeginVertical();

        var newTab = (Tab)ButtonRow((int)currentTab, TabNames, TabNames.Length);
        if (newTab != currentTab)
        {
            currentTab = newTab;
            scroll = Vector2.zero;
        }

        GUILayout.Space(5);

        switch (currentTab)
        {
            case Tab.Character:
                selectedCharacter = DrawList(characterEntries, selectedCharacter);
                break;
            case Tab.Elfin:
                selectedElfin = DrawList(elfinEntries, selectedElfin);
                break;
            case Tab.NeonEgg:
                GUILayout.Label("Form Neon Egg appears as when it hatches:");
                selectedEgg = ButtonRow(selectedEgg, EggNames, 2);
                GUILayout.FlexibleSpace();
                break;
        }

        GUILayout.Space(5);
        GUILayout.Label($"Character: {NameOf(characterEntries, selectedCharacter)}");
        GUILayout.Label($"Elfin: {NameOf(elfinEntries, selectedElfin)}");
        if (!IsOwned(characterEntries, selectedCharacter) || !IsOwned(elfinEntries, selectedElfin))
            GUILayout.Label("Not owned selections are ignored in game.");
        GUILayout.Label($"Neon Egg: {EggNames[Math.Clamp(selectedEgg, 0, EggNames.Length - 1)]}");
        sleepyEffect = GUILayout.Toggle(sleepyEffect, " Show Sleepwalker Zzz effect on other characters");

        if (GUILayout.Button("Apply & Save")) ApplySettings();

        GUILayout.EndVertical();

        GUI.DragWindow(new Rect(0, 0, 10000, 20));
    }

    [HideFromIl2Cpp]
    private int DrawList(List<(int id, string name, bool owned)> entries, int selected)
    {
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));

        selected = DrawEntry(-1, "Default (no override)", selected);
        foreach (var (id, name, owned) in entries)
        {
            GUI.enabled = owned;
            selected = DrawEntry(id, owned ? $"{id}: {name}" : $"{id}: {name} (not owned)", selected);
            GUI.enabled = true;
        }

        GUILayout.EndScrollView();
        return selected;
    }

    [HideFromIl2Cpp]
    private static int ButtonRow(int selected, string[] labels, int perRow)
    {
        for (var i = 0; i < labels.Length; i++)
        {
            if (i % perRow == 0) GUILayout.BeginHorizontal();
            selected = DrawEntry(i, labels[i], selected);
            if (i % perRow == perRow - 1 || i == labels.Length - 1) GUILayout.EndHorizontal();
        }

        return selected;
    }

    [HideFromIl2Cpp]
    private static int DrawEntry(int id, string label, int selected)
    {
        var previous = GUI.backgroundColor;
        if (id == selected) GUI.backgroundColor = Color.cyan;

        if (GUILayout.Button(label)) selected = id;

        GUI.backgroundColor = previous;
        return selected;
    }

    [HideFromIl2Cpp]
    private static string NameOf(List<(int id, string name, bool owned)> entries, int id)
    {
        if (id == -1) return "Default";
        foreach (var entry in entries)
            if (entry.id == id)
                return entry.owned ? entry.name : $"{entry.name} (not owned)";
        return id.ToString();
    }

    [HideFromIl2Cpp]
    private static bool IsOwned(List<(int id, string name, bool owned)> entries, int id)
    {
        if (id == -1) return true;
        foreach (var entry in entries)
            if (entry.id == id)
                return entry.owned;
        return true;
    }

    [HideFromIl2Cpp]
    private void ApplySettings()
    {
        if (!Preferences.IsInitialized) return;

        Preferences.CharacterId = selectedCharacter;
        Preferences.ElfinId = selectedElfin;
        Preferences.EggId = selectedEgg;
        Preferences.SleepyEffect = sleepyEffect;
    }

    private enum Tab
    {
        Character,
        Elfin,
        NeonEgg
    }
}