#if UNITY_EDITOR
using System;
using UnityEditor;

/// <summary>Imports the Blender-generated FBX with a real skeleton and named Legacy animation clips.</summary>
public sealed class DivaRiggedModelImporter : AssetPostprocessor
{
    bool IsDivaRiggedAsset()
    {
        return assetPath.EndsWith("/Resources/Characters/DivaRoach.fbx", StringComparison.OrdinalIgnoreCase);
    }

    void OnPreprocessModel()
    {
        if (!IsDivaRiggedAsset()) return;
        ModelImporter importer = (ModelImporter)assetImporter;
        importer.importAnimation = true;
        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.optimizeGameObjects = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
    }

    // Unity 6 calls this before animation import; defaultClipAnimations supplies the FBX take ranges.
    void OnPreprocessAnimation()
    {
        if (!IsDivaRiggedAsset()) return;
        ModelImporter importer = (ModelImporter)assetImporter;
        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            string clipName = clips[i].name;
            bool loops = clipName == "Idle" || clipName == "Walk" || clipName == "Run" || clipName == "Ride";
            clips[i].loop = loops;
            clips[i].loopTime = loops;
            clips[i].loopPose = loops;
        }
        if (clips.Length > 0)
            importer.clipAnimations = clips;
    }
}
#endif
