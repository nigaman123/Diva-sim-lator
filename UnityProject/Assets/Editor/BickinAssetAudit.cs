#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class BickinAssetAudit
{
    static bool completed;

    static BickinAssetAudit()
    {
        EditorApplication.delayCall += Run;
    }

    static void Run()
    {
        if (completed || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        completed = true;

        var lines = new List<string>();
        lines.Add("BICKIN ASSET AUDIT");
        AuditFolder("Assets/Imported/DowntownCity", lines);
        AuditFolder("Assets/Resources/Kenney", lines);

        string outputPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../BickinAssetAudit.txt"));
        File.WriteAllLines(outputPath, lines.ToArray());
        Debug.Log("BICKIN_ASSET_AUDIT_BEGIN\n" + string.Join("\n", lines.ToArray()) + "\nBICKIN_ASSET_AUDIT_END");
        Debug.Log("Bickin asset audit written to: " + outputPath);
    }

    static void AuditFolder(string folder, List<string> lines)
    {
        lines.Add("");
        lines.Add("FOLDER: " + folder);
        if (!AssetDatabase.IsValidFolder(folder))
        {
            lines.Add("MISSING");
            return;
        }

        AddAssets("PREFABS", AssetDatabase.FindAssets("t:Prefab", new[] { folder }), lines, 250, false);
        AddAssets("MODELS", AssetDatabase.FindAssets("t:Model", new[] { folder }), lines, 250, true);
        AddAssets("ANIMATION CLIPS", AssetDatabase.FindAssets("t:AnimationClip", new[] { folder }), lines, 150, false);
        AddAssets("MATERIALS", AssetDatabase.FindAssets("t:Material", new[] { folder }), lines, 120, false);

        string[] textureGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
        lines.Add("TEXTURES COUNT: " + textureGuids.Length);
        int shown = 0;
        foreach (string guid in textureGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string lower = path.ToLowerInvariant();
            if (lower.Contains("normal") || lower.Contains("_n.") || lower.Contains("_n_") ||
                lower.Contains("rough") || lower.Contains("metal") || lower.Contains("height") ||
                lower.Contains("ao") || lower.Contains("ambient"))
            {
                lines.Add("  MAP: " + path);
                shown++;
                if (shown >= 120) break;
            }
        }
        if (shown == 0) lines.Add("  No clearly named normal/roughness/metallic/height/AO maps found.");
    }

    static void AddAssets(string label, string[] guids, List<string> lines, int limit, bool inspectModels)
    {
        lines.Add(label + " COUNT: " + guids.Length);
        int count = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            string detail = "";
            if (inspectModels)
            {
                GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model != null)
                {
                    int renderers = model.GetComponentsInChildren<Renderer>(true).Length;
                    int skinned = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length;
                    int animators = model.GetComponentsInChildren<Animator>(true).Length;
                    detail = " [renderers=" + renderers + ", skinned=" + skinned + ", animators=" + animators + "]";
                }
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer != null)
                    detail += " [animationType=" + importer.animationType + ", importAnimation=" + importer.importAnimation + "]";
            }
            lines.Add("  " + path + detail);
            count++;
            if (count >= limit) break;
        }
        if (guids.Length > limit) lines.Add("  ... " + (guids.Length - limit) + " more omitted");
    }
}
#endif
