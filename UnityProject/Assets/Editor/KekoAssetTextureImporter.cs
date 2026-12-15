#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public sealed class KekoAssetTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (assetPath.Contains("Assets/Resources/Art/UI/Kenney/")) { TextureImporter ui=(TextureImporter)assetImporter; ui.textureType=TextureImporterType.Sprite; ui.spriteImportMode=SpriteImportMode.Single; ui.alphaIsTransparency=true; ui.maxTextureSize=512; ui.textureCompression=TextureImporterCompression.Compressed; ui.mipmapEnabled=false; return; }
        if (!assetPath.Contains("Assets/Resources/Textures/Real/")) return;
        TextureImporter importer = (TextureImporter)assetImporter;
        importer.maxTextureSize = 1024;
        importer.mipmapEnabled = true;
        importer.textureCompression = TextureImporterCompression.Compressed;
        importer.compressionQuality = 75;
        importer.anisoLevel = 4;
        if (assetPath.EndsWith("_NormalGL.jpg"))
        {
            importer.textureType = TextureImporterType.NormalMap;
            importer.sRGBTexture = false;
        }
        else
        {
            importer.textureType = TextureImporterType.Default;
            // Roughness is a data map, not a color image: keep it linear.
            importer.sRGBTexture = !assetPath.EndsWith("_Roughness.jpg");
        }
    }
}
#endif
