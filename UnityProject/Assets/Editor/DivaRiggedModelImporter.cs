#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

/// <summary>Imports the Blender-generated FBX as a Generic rig with named Legacy clips.</summary>
public sealed class DivaRiggedModelImporter : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.EndsWith("/Resources/Characters/DivaRoach.fbx", StringComparison.OrdinalIgnoreCase))
            return;

        ModelImporter importer = (ModelImporter)assetImporter;
        importer.importAnimation = true;
        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.optimizeGameObjects = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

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
