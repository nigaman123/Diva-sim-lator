#if UNITY_EDITOR
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Guarantees that the bundled Quaternius FBX models are imported and their
/// Resources prefabs are created before the Android player is built.
/// </summary>
public sealed class KekoCharacterBuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder { get { return -1000; } }

    public void OnPreprocessBuild(BuildReport report)
    {
        KekoCharacterAutoSetup.InstallBundledCharacters();

        GameObject player = Resources.Load<GameObject>("Characters/KekoPlayer");
        if (player == null)
            throw new BuildFailedException(
                "KekoPlayer prefab could not be created. Check the bundled Quaternius FBX files and their import errors.");

        Renderer[] renderers = player.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0)
            throw new BuildFailedException("KekoPlayer prefab has no visible mesh renderer.");
    }
}
#endif
