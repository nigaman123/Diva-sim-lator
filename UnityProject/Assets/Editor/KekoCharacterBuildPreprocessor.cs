#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Validates all imported player and NPC Humanoid prefabs before building.</summary>
public sealed class KekoCharacterBuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder { get { return -1000; } }

    public void OnPreprocessBuild(BuildReport report)
    {
        KekoCharacterAutoSetup.InstallBundledCharacters();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        ValidatePrefab("Characters/KekoPlayer", true);
        ValidatePrefab("Characters/People/NPC_00", false);
        ValidatePrefab("Characters/People/NPC_01", false);
        Debug.Log("KEKO SIMULATOR build preflight passed: player and both NPC Humanoid prefabs are valid.");
    }

    static void ValidatePrefab(string resourcePath, bool requireVisibleMesh)
    {
        GameObject prefab = Resources.Load<GameObject>(resourcePath);
        if (prefab == null)
            throw new BuildFailedException("Required character prefab is missing: Resources/" + resourcePath);

        Animator animator = prefab.GetComponentInChildren<Animator>(true);
        if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            throw new BuildFailedException("Character prefab has no valid Humanoid Avatar: " + resourcePath);

        Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0)
            throw new BuildFailedException("Character prefab has no visible mesh renderer: " + resourcePath);
    }
}
#endif
