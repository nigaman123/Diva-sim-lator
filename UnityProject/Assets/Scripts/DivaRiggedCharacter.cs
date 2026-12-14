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

    public static DivaRiggedCharacter Attach(Transform host, Color shellColor, Color clothingColor, Color accentColor)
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
