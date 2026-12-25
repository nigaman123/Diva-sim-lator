#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StarterSceneBuilder
{
    [MenuItem("Game/Build Starter Scene")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var root = new GameObject("Game Bootstrap");
        root.AddComponent<StarterGameBootstrap>();
        const string path = "Assets/Scenes/Starter.unity";
        System.IO.Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, path);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Starter scene created. Add Kenney FBX models, animations and skins under Assets/Resources/Kenney/.");
    }
}
#endif
