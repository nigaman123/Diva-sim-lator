#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class StarterSceneBuilder
{
    const string ScenePath = "Assets/Scenes/Starter.unity";

    static StarterSceneBuilder()
    {
        EditorApplication.delayCall += EnsureScene;
    }

    static void EnsureScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!System.IO.File.Exists(ScenePath)) Build();
        else EnsureBuildSettings();
    }

    [MenuItem("Game/Build Starter Scene")]
    public static void Build()
    {
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Game Bootstrap");
        root.AddComponent<StarterGameBootstrap>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        EnsureBuildSettings();
        AssetDatabase.SaveAssets();
        Debug.Log("Starter scene ready. Import the Kenney FBX/PNG files into Assets/Resources/Kenney/.");
    }

    static void EnsureBuildSettings()
    {
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
    }
}
#endif
