#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public sealed class FootballHumanoidImporter : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        string assetPath=assetPath.Replace("\\","/");
        if(!assetPath.Contains("/Resources/Kenney/Models/") &&
           !assetPath.Contains("/Resources/Kenney/Animations/")) return;

        ModelImporter importer=(ModelImporter)assetImporter;
        importer.importAnimation=true;
        importer.animationType=ModelImporterAnimationType.Human;
        importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
        importer.optimizeGameObjects=false;
        importer.importCameras=false;
        importer.importLights=false;
    }
}
#endif
