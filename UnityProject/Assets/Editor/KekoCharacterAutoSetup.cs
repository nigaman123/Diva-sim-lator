#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEditor.Animations;

/// <summary>
/// Creates the player from the downloaded realistic CC0 humanoid FBX and NPCs from the
/// bundled Quaternius models. The player receives the FBX walk/run animation controller.
/// </summary>
[InitializeOnLoad]
public static class KekoCharacterAutoSetup
{
    const string MaleModel = "Assets/Resources/Characters/Source/man-base-character-rigged.fbx";
    const string FemaleModel = "Assets/QuaterniusCharacters/Superhero_Female_FullBody.fbx";
    const string ControllerPath = "Assets/Resources/Characters/KekoLocomotion.controller";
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
        if (male == null)
        {
            Debug.LogError("Realistic CC0 player FBX is missing. The build must not silently use the old placeholder character.");
            return;
        }
        if (female == null)
        {
            Debug.LogError("Bundled NPC FBX is missing. Check Assets/QuaterniusCharacters.");
            return;
        }

        RuntimeAnimatorController playerController = CreatePlayerController();
        if (playerController == null)
        {
            // Some FBX exports omit animation takes even when the skeleton is valid.
            // Keep the real imported humanoid and let KekoRiggedLocomotion animate its bones.
            Debug.LogWarning("Walk/run clips were not found in the FBX. The imported humanoid will use the built-in smooth bone locomotion instead.");
        }

        Directory.CreateDirectory("Assets/Resources/Characters");
        Directory.CreateDirectory(PeopleFolder);

        bool changed = false;
        if (!File.Exists(PlayerPrefab) || PrefabNeedsRefresh())
            changed |= SavePrefab(male, PlayerPrefab, playerController);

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

    static bool PrefabNeedsRefresh()
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        if (prefab == null) return true;
        Animator animator = prefab.GetComponentInChildren<Animator>(true);
        return animator == null || animator.runtimeAnimatorController == null ||
               animator.runtimeAnimatorController.name != "KekoLocomotion";
    }

    static RuntimeAnimatorController CreatePlayerController()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath(MaleModel);
        AnimationClip walk = null, run = null;
        foreach (Object asset in assets)
        {
            AnimationClip clip = asset as AnimationClip;
            if (clip == null || clip.name.StartsWith("__")) continue;
            string name = clip.name.ToLowerInvariant();
            if (name.Contains("walk")) walk = clip;
            if (name.Contains("run")) run = clip;
        }
        if (walk == null || run == null) return null;

        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        for (int parameterIndex = controller.parameters.Length - 1; parameterIndex >= 0; parameterIndex--)
            controller.RemoveParameter(parameterIndex);
        controller.AddParameter("MoveSpeed", AnimatorControllerParameterType.Float);
        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        foreach (ChildAnimatorState child in machine.states)
            machine.RemoveState(child.state);
        AnimatorState idle = machine.AddState("Idle");
        AnimatorState walking = machine.AddState("Walk");
        AnimatorState running = machine.AddState("Run");
        machine.defaultState = idle;
        walking.motion = walk;
        running.motion = run;
        AddSpeedTransition(idle, walking, AnimatorConditionMode.Greater, .12f);
        AddSpeedTransition(walking, idle, AnimatorConditionMode.Less, .12f);
        AddSpeedTransition(walking, running, AnimatorConditionMode.Greater, .72f);
        AddSpeedTransition(running, walking, AnimatorConditionMode.Less, .72f);
        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    static void AddSpeedTransition(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float threshold)
    {
        AnimatorStateTransition transition = from.AddTransition(to);
        transition.hasExitTime = false;
        transition.duration = .12f;
        transition.AddCondition(mode, threshold, "MoveSpeed");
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
        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            if (!clips[i].loopTime)
            {
                clips[i].loopTime = true;
                changed = true;
            }
        }
        if (clips.Length > 0) importer.clipAnimations = clips;
        if (changed) importer.SaveAndReimport();
    }

    static bool SavePrefab(GameObject source, string destination, RuntimeAnimatorController controller = null)
    {
        if (source == null) return false;
        GameObject instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
        if (instance == null) instance = Object.Instantiate(source);
        try
        {
            instance.name = Path.GetFileNameWithoutExtension(destination);
            if (controller != null)
            {
                Animator animator = instance.GetComponentInChildren<Animator>(true);
                if (animator == null) animator = instance.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
            }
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
