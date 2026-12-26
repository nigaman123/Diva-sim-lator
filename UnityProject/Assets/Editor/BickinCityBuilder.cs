#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

[InitializeOnLoad]
public class BickinCityBuilder : IPreprocessBuildWithReport
{
    const string Source = "Assets/Imported/DowntownCity";
    const string OutputFolder = "Assets/Resources/BickinCity";
    const string OutputPrefab = OutputFolder + "/City.prefab";
    static bool ran;
    public int callbackOrder => 0;
    public void OnPreprocessBuild(BuildReport report) { BuildCityPrefab(); }

    static BickinCityBuilder()
    {
        EditorApplication.delayCall += BuildCityPrefab;
    }

    public static void BuildCityPrefab()
    {
        if (ran || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        ran = true;
        if (!AssetDatabase.IsValidFolder(Source))
        {
            Debug.LogError("Bickin Downtown City import folder missing: " + Source);
            return;
        }

        var prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { Source })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(x => x != null).ToList();
        var models = AssetDatabase.FindAssets("t:Model", new[] { Source })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(x => x != null).ToList();
        var all = prefabs.Concat(models).GroupBy(x => x.GetInstanceID()).Select(g => g.First()).ToList();

        var roads = all.Where(x => HasAny(x.name, "road", "street", "sidewalk", "side_walk", "asphalt", "pavement")).ToList();
        var buildings = all.Where(x => HasAny(x.name, "building", "house", "shop", "store", "office", "block", "commercial")).ToList();
        if (buildings.Count == 0)
            buildings = all.Where(x => !HasAny(x.name, "tree", "car", "prop", "road", "street", "lamp", "light", "fence")).Take(12).ToList();

        EnsureFolder("Assets/Resources");
        EnsureFolder(OutputFolder);
        var root = new GameObject("Downtown City - Bickin");
        const string roadMaterialPath = OutputFolder + "/CityRoad.mat";
        var roadMat = AssetDatabase.LoadAssetAtPath<Material>(roadMaterialPath);
        if (roadMat == null)
        {
            roadMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            roadMat.color = new Color(0.16f, 0.17f, 0.18f);
            AssetDatabase.CreateAsset(roadMat, roadMaterialPath);
        }
        MakeRoad(root.transform, "Main Road North-South", new Vector3(0f, -0.06f, 0f), new Vector3(2.8f, 0.1f, 52f), roadMat);
        MakeRoad(root.transform, "Main Road East-West", new Vector3(0f, -0.06f, 0f), new Vector3(52f, 0.1f, 2.8f), roadMat);

        int roadCount = 0;
        foreach (var asset in roads.Take(8))
        {
            Vector3 pos = roadCount % 2 == 0
                ? new Vector3((roadCount - 4) * 5f, 0f, 0f)
                : new Vector3(0f, 0f, (roadCount - 4) * 5f);
            PlaceAsset(root.transform, asset, pos, Quaternion.Euler(0f, roadCount % 2 == 0 ? 0f : 90f, 0f), "Road");
            roadCount++;
        }

        Vector3[] slots = {
            new Vector3(-15f,0f,-13f), new Vector3(15f,0f,-13f),
            new Vector3(-15f,0f,13f), new Vector3(15f,0f,13f),
            new Vector3(-25f,0f,-4f), new Vector3(25f,0f,4f),
            new Vector3(-8f,0f,-24f), new Vector3(8f,0f,24f),
            new Vector3(-25f,0f,16f), new Vector3(25f,0f,-16f),
            new Vector3(-8f,0f,24f), new Vector3(8f,0f,-24f)
        };
        int placed = 0;
        foreach (var asset in buildings.Take(slots.Length))
        {
            PlaceAsset(root.transform, asset, slots[placed], Quaternion.Euler(0f, (placed * 73) % 360, 0f), "Building");
            placed++;
        }

        // Ground and curb strips guarantee a continuous walkable street surface.
        MakeRoad(root.transform, "City Ground", new Vector3(0f, -0.12f, 0f), new Vector3(62f, 0.2f, 62f), roadMat);
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, OutputPrefab);
        UnityEngine.Object.DestroyImmediate(root);
        AssetDatabase.SaveAssets();
        Debug.Log("BICKIN_DOWNTOWN_CITY_BUILT: prefab=" + (saved != null) +
            ", sourcePrefabs=" + prefabs.Count + ", sourceModels=" + models.Count +
            ", roadAssetsPlaced=" + roadCount + ", buildingAssetsPlaced=" + placed +
            ", output=" + OutputPrefab);
    }

    static bool HasAny(string value, params string[] words)
    {
        string n = value.ToLowerInvariant();
        return words.Any(w => n.Contains(w));
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string name = System.IO.Path.GetFileName(path);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, name);
    }

    static void MakeRoad(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
    {
        var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
        road.name = name;
        road.transform.SetParent(parent, false);
        road.transform.localPosition = position;
        road.transform.localScale = scale;
        road.GetComponent<Renderer>().sharedMaterial = material;
    }

    static void PlaceAsset(Transform parent, GameObject asset, Vector3 position, Quaternion rotation, string prefix)
    {
        GameObject instance = PrefabUtility.InstantiatePrefab(asset) as GameObject;
        if (instance == null) instance = UnityEngine.Object.Instantiate(asset);
        instance.name = prefix + " - " + asset.name;
        instance.transform.SetParent(parent, false);
        instance.transform.localPosition = position;
        instance.transform.localRotation = rotation;
        instance.isStatic = true;

        foreach (var filter in instance.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.sharedMesh == null || filter.GetComponent<Collider>() != null) continue;
            var collider = filter.gameObject.AddComponent<MeshCollider>();
            collider.sharedMesh = filter.sharedMesh;
        }
        foreach (var box in instance.GetComponentsInChildren<BoxCollider>(true)) box.enabled = true;
    }
}
#endif
