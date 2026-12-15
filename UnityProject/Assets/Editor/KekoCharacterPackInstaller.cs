#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Imports only free character assets selected by the project owner.
/// Player source: Quaternius Universal Base Characters (free CC0).
/// NPC source: City-Themed Low-Poly Characters (free Unity Asset Store pack).
/// </summary>
public sealed class KekoCharacterPackInstaller : EditorWindow
{
    GameObject playerModel;
    readonly List<GameObject> npcModels = new List<GameObject>();

    [MenuItem("Tools/Keko Simulator/Free Character Pack Installer")]
    static void Open()
    {
        GetWindow<KekoCharacterPackInstaller>("Free Keko Characters");
    }

    void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "FREE ONLY. Player: choose the Regular Male model from Quaternius Universal Base Characters. " +
            "NPCs: choose varied models from City-Themed Low-Poly Characters. Both packs have free downloads; " +
            "no paid Asset Store package is required.",
            MessageType.Info);

        EditorGUILayout.LabelField("Player — Quaternius Universal Base Characters (CC0)", EditorStyles.boldLabel);
        playerModel = (GameObject)EditorGUILayout.ObjectField("Player model", playerModel, typeof(GameObject), false);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("NPCs — City-Themed Low-Poly Characters (FREE)", EditorStyles.boldLabel);
        for (int i = 0; i < npcModels.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            npcModels[i] = (GameObject)EditorGUILayout.ObjectField("NPC " + (i + 1), npcModels[i], typeof(GameObject), false);
            if (GUILayout.Button("−", GUILayout.Width(24))) { npcModels.RemoveAt(i); i--; }
            EditorGUILayout.EndHorizontal();
        }
        if (npcModels.Count < 12 && GUILayout.Button("Add NPC slot")) npcModels.Add(null);

        EditorGUILayout.Space(12);
        using (new EditorGUI.DisabledScope(playerModel == null && npcModels.TrueForAll(x => x == null)))
        {
            if (GUILayout.Button("Install free character models", GUILayout.Height(32)))
                Install();
        }
    }

    void Install()
    {
        string characters = "Assets/Resources/Characters";
        string npcFolder = characters + "/LowPolyPeople";
        Directory.CreateDirectory(characters);
        Directory.CreateDirectory(npcFolder);

        int copied = 0;
        if (playerModel != null && SaveAsPrefab(playerModel, characters + "/KekoPlayer.prefab"))
            copied++;

        // Clear only installer-owned NPC prefabs, leaving imported source assets untouched.
        string[] oldPrefabs = AssetDatabase.FindAssets("t:Prefab", new[] { npcFolder });
        foreach (string guid in oldPrefabs)
        {
            string oldPath = AssetDatabase.GUIDToAssetPath(guid);
            if (oldPath.EndsWith(".prefab")) AssetDatabase.DeleteAsset(oldPath);
        }

        int npcNumber = 0;
        for (int i = 0; i < npcModels.Count; i++)
        {
            if (npcModels[i] == null) continue;
            string destination = npcFolder + "/NPC_" + npcNumber.ToString("00") + ".prefab";
            if (SaveAsPrefab(npcModels[i], destination)) { copied++; npcNumber++; }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EditorUtility.DisplayDialog("Keko Simulator",
            copied + " free character prefab(s) installed. Player: " + (playerModel != null ? "selected" : "built-in fallback") +
            ". NPC models: " + npcNumber + ". Check the Console and test in Play Mode.",
            "OK");
    }

    static bool SaveAsPrefab(GameObject source, string destination)
    {
        string sourcePath = AssetDatabase.GetAssetPath(source);
        if (string.IsNullOrEmpty(sourcePath) || !sourcePath.StartsWith("Assets/"))
        {
            Debug.LogError("Choose a model imported into this Unity project: " + source.name);
            return false;
        }

        GameObject instance = null;
        try
        {
            instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
            if (instance == null) instance = Instantiate(source);
            instance.name = source.name;
            PrefabUtility.SaveAsPrefabAsset(instance, destination);
            return AssetDatabase.LoadAssetAtPath<GameObject>(destination) != null;
        }
        finally
        {
            if (instance != null) DestroyImmediate(instance);
        }
    }
}
#endif
