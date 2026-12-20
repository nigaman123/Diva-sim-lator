#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Automatically creates the player and resident prefabs from the bundled Quaternius
/// humanoid FBX files. No manual asset-pack import step is required.
/// </summary>
[InitializeOnLoad]
public static class KekoCharacterAutoSetup
{
    const string MaleModel = "Assets/QuaterniusCharacters/Superhero_Male_FullBody.fbx";
    const string FemaleModel = "Assets/QuaterniusCharacters/Superhero_Female_FullBody.fbx";
    const string PlayerPrefab = "Assets/Resources/Characters/KekoPlayer.prefab";
    const string PeopleFolder = "Assets/Resources/Characters/People";

    static KekoCharacterAutoSetup()
    {
        EditorApplication.delayCall += InstallBundledCharacters;
    }

    [MenuItem("Tools/Keko Simulator/Install Bundled 3D Characters")]
    public static void InstallBundledCharacters()
    {
        ConfigureHumanoidImport(MaleModel);
        ConfigureHumanoidImport(FemaleModel);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        GameObject male = AssetDatabase.LoadAssetAtPath<GameObject>(MaleModel);
        GameObject female = AssetDatabase.LoadAssetAtPath<GameObject>(FemaleModel);
        if (male == null || female == null)
        {
            Debug.LogWarning("Keko character FBX files are not imported yet. Check Assets/QuaterniusCharacters.");
            return;
        }

        Directory.CreateDirectory("Assets/Resources/Characters");
        Directory.CreateDirectory(PeopleFolder);

        bool changed = false;
        if (!File.Exists(PlayerPrefab))
            changed |= SavePrefab(male, PlayerPrefab);

        if (!File.Exists(PeopleFolder + "/NPC_00.prefab"))
            changed |= SavePrefab(male, PeopleFolder + "/NPC_00.prefab");
        if (!File.Exists(PeopleFolder + "/NPC_01.prefab"))
            changed |= SavePrefab(female, PeopleFolder + "/NPC_01.prefab");

        if (changed)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("KEKO SIMULATOR: bundled humanoid player and NPC prefabs are ready.");
        }
    }

    static void ConfigureHumanoidImport(string path)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null) return;
        bool changed = false;
        if (importer.animationType != ModelImporterAnimationType.Human)
        {
            importer.animationType = ModelImporterAnimationType.Human;
            changed = true;
        }
        if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            changed = true;
        }
        if (!importer.importAnimation)
        {
            importer.importAnimation = true;
            changed = true;
        }
        if (changed) importer.SaveAndReimport();
    }

    static bool SavePrefab(GameObject source, string destination)
    {
        if (source == null) return false;
        GameObject instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
        if (instance == null) instance = Object.Instantiate(source);
        try
        {
            instance.name = Path.GetFileNameWithoutExtension(destination);
            PrefabUtility.SaveAsPrefabAsset(instance, destination);
            return AssetDatabase.LoadAssetAtPath<GameObject>(destination) != null;
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }
}
#endif
