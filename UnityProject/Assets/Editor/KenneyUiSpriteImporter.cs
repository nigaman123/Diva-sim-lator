#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class KenneyUiSpriteImporter
{
    const string UiFolder = "Assets/Resources/KenneyUI";

    static KenneyUiSpriteImporter()
    {
        EditorApplication.delayCall += ConfigureSprites;
    }

    static void ConfigureSprites()
    {
        if (!AssetDatabase.IsValidFolder(UiFolder)) return;
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { UiFolder });
        bool changed = false;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null || !path.ToLowerInvariant().EndsWith(".png")) continue;
            if (importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                importer.mipmapEnabled)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
                changed = true;
            }
        }
        if (changed) Debug.Log("Kenney UI PNG files configured as optimized sprites.");
    }
}
#endif
