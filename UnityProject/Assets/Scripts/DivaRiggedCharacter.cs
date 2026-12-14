using System;
using UnityEngine;

/// <summary>
/// Loads the imported, armature-driven cockroach model and its Legacy animation takes.
/// If the FBX is not yet generated/imported, the existing procedural character remains visible.
/// </summary>
public sealed class DivaRiggedCharacter : MonoBehaviour
{
    Animation animationPlayer;
    string currentMotion = "";
    bool knockedDown;
    bool recovering;
    float fallEndsAt;
    float getUpEndsAt;
    GameObject visual;

    public bool IsKnockedDown { get { return knockedDown || recovering; } }
    public bool IsReady { get { return visual != null && animationPlayer != null && animationPlayer.GetClip("Idle") != null; } }

    public static DivaRiggedCharacter Attach(Transform host, Color shellColor, Color clothingColor, Color accentColor, int styleVariant = 0)
    {
        if (host == null) return null;

        GameObject model = Resources.Load<GameObject>("Characters/DivaRoach");
        if (model == null)
        {
            Debug.LogWarning("Diva rigged model is not imported yet. Procedural fallback remains active.");
            return null;
        }

        GameObject instance = Instantiate(model, host, false);
        instance.name = "Diva rigged cockroach";
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;

        // Hide only the old placeholder meshes; keep the host, collider, camera target and scripts.
        Renderer[] allRenderers = host.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < allRenderers.Length; i++)
        {
            Renderer candidate = allRenderers[i];
            if (candidate != null && !candidate.transform.IsChildOf(instance.transform))
                candidate.enabled = false;
        }

        DivaRiggedCharacter rig = host.GetComponent<DivaRiggedCharacter>();
        if (rig == null) rig = host.gameObject.AddComponent<DivaRiggedCharacter>();
        rig.visual = instance;
        rig.animationPlayer = instance.GetComponent<Animation>();
        if (rig.animationPlayer == null) rig.animationPlayer = instance.AddComponent<Animation>();
        rig.animationPlayer.playAutomatically = false;
        rig.animationPlayer.cullingType = AnimationCullingType.AlwaysAnimate;

        AnimationClip[] clips = Resources.LoadAll<AnimationClip>("Characters/DivaRoach");
        for (int i = 0; i < clips.Length; i++)
        {
            AnimationClip clip = clips[i];
            if (clip == null || !clip.legacy) continue;
            if (rig.animationPlayer.GetClip(clip.name) == null)
                rig.animationPlayer.AddClip(clip, clip.name);
        }

        rig.ApplyPalette(shellColor, clothingColor, accentColor);
        rig.ApplyStyle(styleVariant, accentColor);
        rig.Play("Idle");
        if (!rig.IsReady)
            Debug.LogWarning("Diva FBX loaded, but the expected Idle animation clip was not found. Check the FBX take names.");
        return rig;
    }

    void ApplyPalette(Color shell, Color clothing, Color accent)
    {
        if (visual == null) return;
        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null) continue;
            Material[] materials = renderer.sharedMaterials;
            for (int materialIndex = 0; materialIndex < materials.Length; materialIndex++)
            {
                Material material = materials[materialIndex];
                if (material == null) continue;
                string name = material.name.ToLowerInvariant();
                Color color;
                if (name.Contains("shell")) color = shell;
                else if (name.Contains("cloth")) color = clothing;
                else if (name.Contains("accent")) color = accent;
                else continue;

                MaterialPropertyBlock block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block, materialIndex);
                block.SetColor("_Color", color);
                block.SetColor("_BaseColor", color);
                renderer.SetPropertyBlock(block, materialIndex);
            }
        }
    }

    void ApplyStyle(int variant, Color accent)
    {
        if (visual == null || variant <= 0) return;
        Transform head = visual.transform;
        PrimitiveType type = PrimitiveType.Sphere;
        Vector3 position = new Vector3(0f, 1.31f, 0.38f);
        Vector3 scale = new Vector3(0.32f, 0.11f, 0.29f);
        Color color = accent;
        switch (variant % 7)
        {
            case 1:
                type = PrimitiveType.Cylinder;
                position = new Vector3(0f, 1.33f, 0.36f);
                scale = new Vector3(0.29f, 0.07f, 0.29f);
                break;
            case 2:
                type = PrimitiveType.Cube;
                position = new Vector3(0f, 1.04f, 0.59f);
                scale = new Vector3(0.43f, 0.065f, 0.075f);
                color = new Color(0.08f, 0.07f, 0.065f);
                break;
            case 3:
                type = PrimitiveType.Sphere;
                position = new Vector3(0.28f, 1.23f, 0.37f);
                scale = new Vector3(0.18f, 0.14f, 0.11f);
                break;
            case 4:
                type = PrimitiveType.Sphere;
                position = new Vector3(0f, 1.33f, 0.38f);
                scale = new Vector3(0.15f, 0.15f, 0.15f);
                break;
            case 5:
                type = PrimitiveType.Cylinder;
                position = new Vector3(0f, 1.36f, 0.36f);
                scale = new Vector3(0.25f, 0.08f, 0.25f);
                color = new Color(0.95f, 0.68f, 0.12f);
                break;
            case 6:
                type = PrimitiveType.Cube;
                position = new Vector3(0f, 1.27f, 0.38f);
                scale = new Vector3(0.45f, 0.075f, 0.13f);
                break;
        }
        GameObject accessory = GameObject.CreatePrimitive(type);
        accessory.name = "Diva style accessory";
        accessory.transform.SetParent(head, false);
        accessory.transform.localPosition = position;
        accessory.transform.localScale = scale;
        Collider accessoryCollider = accessory.GetComponent<Collider>();
        if (accessoryCollider != null) Destroy(accessoryCollider);
        Shader shader = Resources.Load<Shader>("DivaFallback");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader != null)
        {
            Material material = new Material(shader);
            material.color = color;
            accessory.GetComponent<Renderer>().sharedMaterial = material;
        }
        else
        {
            Debug.LogError("DivaFallback shader could not be loaded for character accessory.");
        }
    }

    void Play(string clipName)
    {
        if (animationPlayer == null || animationPlayer.GetClip(clipName) == null) return;
        if (currentMotion == clipName && animationPlayer.IsPlaying(clipName)) return;
        AnimationState state = animationPlayer[clipName];
        if (state == null) return;
        state.wrapMode = (clipName == "Fall" || clipName == "GetUp") ? WrapMode.Once : WrapMode.Loop;
        animationPlayer.CrossFade(clipName, 0.12f, PlayMode.StopAll);
        currentMotion = clipName;
    }

    public void SetLocomotion(bool moving, bool running, bool riding)
    {
        if (IsKnockedDown) return;
        if (riding) Play("Ride");
        else if (!moving) Play("Idle");
        else Play(running ? "Run" : "Walk");
    }

    public void KnockDown(float duration)
    {
        if (IsKnockedDown) return;
        knockedDown = true;
        recovering = false;
        fallEndsAt = Time.time + Mathf.Clamp(duration, 0.55f, 2.5f);
        Play("Fall");
    }

    void Update()
    {
        if (knockedDown && Time.time >= fallEndsAt)
        {
            knockedDown = false;
            recovering = true;
            getUpEndsAt = Time.time + 1.0f;
            Play("GetUp");
        }
        else if (recovering && Time.time >= getUpEndsAt)
        {
            recovering = false;
            Play("Idle");
        }
    }
}
