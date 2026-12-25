#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public sealed class KenneyFbxImporter : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("/Resources/Kenney/Animations/")) return;
        ModelImporter importer = (ModelImporter)assetImporter;
        importer.importAnimation = true;
        importer.animationType = ModelImporterAnimationType.Legacy;
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
    }
}
#endif
