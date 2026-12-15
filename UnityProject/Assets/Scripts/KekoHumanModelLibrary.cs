using UnityEngine;

/// <summary>
/// Optional runtime bridge for user-imported Low Poly Animated People prefabs.
/// The procedural NPC remains the fallback when no pack prefab is installed.
/// </summary>
public static class KekoHumanModelLibrary
{
    static GameObject[] cachedNpcPrefabs;

    static GameObject[] GetNpcPrefabs()
    {
        if (cachedNpcPrefabs != null) return cachedNpcPrefabs;
        cachedNpcPrefabs = Resources.LoadAll<GameObject>("Characters/LowPolyPeople");
        System.Array.Sort(cachedNpcPrefabs, (a, b) => string.Compare(a != null ? a.name : "", b != null ? b.name : "", System.StringComparison.Ordinal));
        return cachedNpcPrefabs;
    }

    public static bool AttachNpc(Transform host, int npcIndex)
    {
        if (host == null) return false;
        GameObject[] prefabs = GetNpcPrefabs();
        if (prefabs == null || prefabs.Length == 0) return false;

        GameObject prefab = prefabs[Mathf.Abs(npcIndex) % prefabs.Length];
        if (prefab == null) return false;

        GameObject instance = Object.Instantiate(prefab, host, false);
        instance.name = "Imported Low Poly Animated Person";
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        Renderer[] modelRenderers = instance.GetComponentsInChildren<Renderer>(true);
        bool hasBounds = false;
        Bounds bounds = new Bounds(host.position, Vector3.zero);
        for (int i = 0; i < modelRenderers.Length; i++)
        {
            Renderer renderer = modelRenderers[i];
            if (renderer == null || !renderer.enabled) continue;
            if (!hasBounds) { bounds = renderer.bounds; hasBounds = true; }
            else bounds.Encapsulate(renderer.bounds);
        }

        if (!hasBounds || bounds.size.y < 0.05f)
        {
            Object.Destroy(instance);
            return false;
        }

        float scale = Mathf.Clamp(1.72f / bounds.size.y, 0.05f, 12f);
        Vector3 centerOffset = bounds.center - host.position;
        float feetOffset = bounds.min.y - host.position.y;
        instance.transform.localScale = Vector3.one * scale;
        instance.transform.localPosition = new Vector3(-centerOffset.x * scale, -feetOffset * scale, -centerOffset.z * scale);

        Renderer[] allRenderers = host.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < allRenderers.Length; i++)
        {
            Renderer renderer = allRenderers[i];
            if (renderer == null) continue;
            if (!renderer.transform.IsChildOf(instance.transform) && renderer.transform != instance.transform)
                renderer.enabled = false;
        }

        DivaHumanoidAnimator proceduralAnimator = host.GetComponent<DivaHumanoidAnimator>();
        if (proceduralAnimator != null) proceduralAnimator.enabled = false;

        Animator animator = instance.GetComponentInChildren<Animator>(true);
        if (animator != null)
        {
            animator.applyRootMotion = false;
            if (animator.runtimeAnimatorController == null) animator.enabled = false;
        }

        return true;
    }
}
