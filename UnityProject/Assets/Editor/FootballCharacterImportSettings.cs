using UnityEditor;

public sealed class FootballCharacterImportSettings : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        string path = assetPath.Replace("\\\\", "/");
        if (!path.Contains("/Resources/FootballPlayers/") && !path.Contains("/Resources/Kenney/Models/") && !path.Contains("/Resources/Kenney/Animations/")) return;
        ModelImporter model = (ModelImporter)assetImporter;
        model.importAnimation = true;
        model.animationType = ModelImporterAnimationType.Legacy;
        model.animationCompression = ModelImporterAnimationCompression.Optimal;
    }
}
