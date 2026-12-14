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
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.optimizeGameObjects = false;
        importer.importCameras = false;
        importer.importLights = false;
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
        importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

        ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            string clipName = clips[i].name;
            clips[i].legacy = true;
            clips[i].loopTime = clipName == "Idle" || clipName == "Walk" || clipName == "Run" || clipName == "Ride";
            clips[i].loopPose = clips[i].loopTime;
        }
        if (clips.Length > 0)
            importer.clipAnimations = clips;
    }
}
#endif
