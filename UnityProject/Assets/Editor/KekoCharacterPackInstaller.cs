#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>Copies user-selected Asset Store character prefabs into Resources paths used by the game.</summary>
public sealed class KekoCharacterPackInstaller : EditorWindow
{
    GameObject playerPrefab;
    readonly List<GameObject> npcPrefabs = new List<GameObject>();

    [MenuItem("Tools/Keko Simulator/Character Pack Installer")]
    static void Open()
    {
        GetWindow<KekoCharacterPackInstaller>("Keko Character Packs");
    }

    void OnGUI()
    {
        EditorGUILayout.HelpBox(
            "Player: choose one Advanced People Pack 2 prefab. NPCs: choose varied Low Poly Animated People prefabs. " +
            "The paid packs must first be imported through your own Unity Asset Store account.",
            MessageType.Info);

        EditorGUILayout.LabelField("Player — Advanced People Pack 2", EditorStyles.boldLabel);
        playerPrefab = (GameObject)EditorGUILayout.ObjectField("Player prefab", playerPrefab, typeof(GameObject), false);

        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("NPCs — Low Poly Animated People", EditorStyles.boldLabel);
        for (int i = 0; i < npcPrefabs.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            npcPrefabs[i] = (GameObject)EditorGUILayout.ObjectField("NPC " + (i + 1), npcPrefabs[i], typeof(GameObject), false);
            if (GUILayout.Button("−", GUILayout.Width(24))) { npcPrefabs.RemoveAt(i); i--; }
            EditorGUILayout.EndHorizontal();
        }
        if (npcPrefabs.Count < 12 && GUILayout.Button("Add NPC slot")) npcPrefabs.Add(null);

        EditorGUILayout.Space(12);
        using (new EditorGUI.DisabledScope(playerPrefab == null && npcPrefabs.TrueForAll(x => x == null)))
        {
            if (GUILayout.Button("Install selected character prefabs", GUILayout.Height(32)))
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
        if (playerPrefab != null)
        {
            if (CopyPrefab(playerPrefab, characters + "/KekoPlayer.prefab")) copied++;
        }

        int npcNumber = 0;
        for (int i = 0; i < npcPrefabs.Count; i++)
        {
            if (npcPrefabs[i] == null) continue;
            string destination = npcFolder + "/NPC_" + npcNumber.ToString("00") + ".prefab";
            if (CopyPrefab(npcPrefabs[i], destination)) { copied++; npcNumber++; }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        EditorUtility.DisplayDialog("Keko Simulator",
            copied + " prefab asset(s) copied. Player: " + (playerPrefab != null ? "selected" : "fallback") +
            ". NPC prefabs: " + npcNumber + ". Run a Play Mode test and check the Console.",
            "OK");
    }

    static bool CopyPrefab(GameObject source, string destination)
    {
        string sourcePath = AssetDatabase.GetAssetPath(source);
        if (string.IsNullOrEmpty(sourcePath) || !sourcePath.StartsWith("Assets/"))
        {
            Debug.LogError("Selected character must be an imported project asset: " + source.name);
            return false;
        }
        if (sourcePath == destination) return true;
        if (AssetDatabase.LoadAssetAtPath<GameObject>(destination) != null)
            AssetDatabase.DeleteAsset(destination);
        bool success = AssetDatabase.CopyAsset(sourcePath, destination);
        if (!success) Debug.LogError("Could not copy " + sourcePath + " to " + destination);
        return success;
    }
}
#endif
