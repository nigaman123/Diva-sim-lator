using System;
using UnityEngine;

/// <summary>Lightweight locomotion for the bundled Humanoid FBX without an Animator Controller.</summary>
[DisallowMultipleComponent]
public sealed class KekoRiggedLocomotion : MonoBehaviour
{
    Animator avatar;
    Transform hips, spine, chest, upperChest, head;
    Transform leftUpperArm, rightUpperArm, leftLowerArm, rightLowerArm;
    Transform leftUpperLeg, rightUpperLeg, leftLowerLeg, rightLowerLeg, leftFoot, rightFoot;
    Quaternion hipsRest, spineRest, chestRest, upperChestRest, headRest;
    Quaternion leftUpperArmRest, rightUpperArmRest, leftLowerArmRest, rightLowerArmRest;
    Quaternion leftUpperLegRest, rightUpperLegRest, leftLowerLegRest, rightLowerLegRest, leftFootRest, rightFootRest;
    Vector3 chestPosition;
    bool moving, running, riding, tucked, wheelie, usesImportedClips;
    float gait, gaitRate, moveBlend, runBlend;
    int actionPose;
    float actionClock;
    const float ActionDuration = .72f;

    public static event Action<Vector3> PlayerActionTriggered;

    public void PlayNonContactAction(bool kick)
    {
        if (avatar == null || riding) return;
        actionPose = kick ? 2 : 1;
        actionClock = 0f;
        PlayerActionTriggered?.Invoke(transform.position);
    }

    public void Initialize(Animator source, bool addStarterOutfit = false)
    {
        avatar = source;
        usesImportedClips = avatar != null && avatar.runtimeAnimatorController != null;
        if (avatar == null || avatar.avatar == null || !avatar.avatar.isHuman)
        {
            Debug.LogWarning("Keko locomotion: imported model has no Humanoid Avatar; using its static pose.");
            enabled = false;
            return;
        }
        hips = Bone(HumanBodyBones.Hips); spine = Bone(HumanBodyBones.Spine);
        chest = Bone(HumanBodyBones.Chest); upperChest = Bone(HumanBodyBones.UpperChest);
        head = Bone(HumanBodyBones.Head);
        leftUpperArm = Bone(HumanBodyBones.LeftUpperArm); rightUpperArm = Bone(HumanBodyBones.RightUpperArm);
        leftLowerArm = Bone(HumanBodyBones.LeftLowerArm); rightLowerArm = Bone(HumanBodyBones.RightLowerArm);
        leftUpperLeg = Bone(HumanBodyBones.LeftUpperLeg); rightUpperLeg = Bone(HumanBodyBones.RightUpperLeg);
        leftLowerLeg = Bone(HumanBodyBones.LeftLowerLeg); rightLowerLeg = Bone(HumanBodyBones.RightLowerLeg);
        leftFoot = Bone(HumanBodyBones.LeftFoot); rightFoot = Bone(HumanBodyBones.RightFoot);
        hipsRest = Rest(hips); spineRest = Rest(spine); chestRest = Rest(chest);
        upperChestRest = Rest(upperChest); headRest = Rest(head);
        leftUpperArmRest = Rest(leftUpperArm); rightUpperArmRest = Rest(rightUpperArm);
        leftLowerArmRest = Rest(leftLowerArm); rightLowerArmRest = Rest(rightLowerArm);
        leftUpperLegRest = Rest(leftUpperLeg); rightUpperLegRest = Rest(rightUpperLeg);
        leftLowerLegRest = Rest(leftLowerLeg); rightLowerLegRest = Rest(rightLowerLeg);
        leftFootRest = Rest(leftFoot); rightFootRest = Rest(rightFoot);
        chestPosition = chest != null ? chest.localPosition : Vector3.zero;
    }

    Transform Bone(HumanBodyBones bone) { try { return avatar.GetBoneTransform(bone); } catch { return null; } }
    static Quaternion Rest(Transform bone) { return bone != null ? bone.localRotation : Quaternion.identity; }

    public void SetMotion(bool isMoving, bool isRunning, bool isRiding, bool isTucked, bool isWheelie)
    {
        moving = isMoving; running = isRunning; riding = isRiding; tucked = isTucked; wheelie = isWheelie;
    }

    void LateUpdate()
    {
        if (avatar == null) return;

        // Prefer the actual walk/run takes shipped with the rigged CC0 FBX.
        // The speed parameter blends through explicit Idle, Walk and Run states.
        if (usesImportedClips)
        {
            float targetSpeed = !moving || riding ? 0f : (running ? 1f : .42f);
            avatar.SetFloat("MoveSpeed", targetSpeed, .12f, Time.deltaTime);
            ApplyActionPose();
            return;
        }

        // Smoothly blend from idle to walking and then running; no pose snapping.
        float targetMove = moving && !riding ? 1f : 0f;
        float targetRun = moving && running && !riding ? 1f : 0f;
        moveBlend = Mathf.MoveTowards(moveBlend, targetMove, Time.deltaTime * 4.5f);
        runBlend = Mathf.MoveTowards(runBlend, targetRun, Time.deltaTime * 3.5f);
        float desiredRate = Mathf.Lerp(0f, Mathf.Lerp(7.8f, 11.8f, runBlend), moveBlend);
        gaitRate = Mathf.Lerp(gaitRate, desiredRate, 1f - Mathf.Exp(-Time.deltaTime * 7f));
        gait += Time.deltaTime * gaitRate;

        float cycle = Mathf.Sin(gait);
        float oppositeCycle = Mathf.Sin(gait + Mathf.PI);
        float stride = cycle * Mathf.Lerp(0f, 27f, moveBlend) * Mathf.Lerp(1f, 1.18f, runBlend);
        float oppositeStride = oppositeCycle * Mathf.Lerp(0f, 27f, moveBlend) * Mathf.Lerp(1f, 1.18f, runBlend);
        float kneeLeft = Mathf.Max(0f, -stride) * Mathf.Lerp(.52f, .68f, runBlend);
        float kneeRight = Mathf.Max(0f, -oppositeStride) * Mathf.Lerp(.52f, .68f, runBlend);
        float leftFootRoll = Mathf.Clamp(stride * .34f, -10f, 12f);
        float rightFootRoll = Mathf.Clamp(oppositeStride * .34f, -10f, 12f);
        float idle = Mathf.Sin(Time.time * 1.65f);
        float armSwing = riding ? -24f : 0f;
        float blendSharpness = 1f - Mathf.Exp(-Time.deltaTime * 11f);

        Blend(leftUpperLeg, leftUpperLegRest, Quaternion.Euler(stride, 0f, 0f), 11f);
        Blend(rightUpperLeg, rightUpperLegRest, Quaternion.Euler(oppositeStride, 0f, 0f), 11f);
        Blend(leftLowerLeg, leftLowerLegRest, Quaternion.Euler(kneeLeft, 0f, 0f), 12f);
        Blend(rightLowerLeg, rightLowerLegRest, Quaternion.Euler(kneeRight, 0f, 0f), 12f);
        Blend(leftFoot, leftFootRest, Quaternion.Euler(-leftFootRoll + Mathf.Max(0f, -stride) * .12f, 0f, 0f), 10f);
        Blend(rightFoot, rightFootRest, Quaternion.Euler(-rightFootRoll + Mathf.Max(0f, -oppositeStride) * .12f, 0f, 0f), 10f);

        Blend(leftUpperArm, leftUpperArmRest, Quaternion.Euler(-stride * .62f + armSwing, 0f, riding ? -8f : 0f), 11f);
        Blend(rightUpperArm, rightUpperArmRest, Quaternion.Euler(-oppositeStride * .62f + armSwing, 0f, riding ? 8f : 0f), 11f);
        Blend(leftLowerArm, leftLowerArmRest, Quaternion.Euler(riding ? -18f : Mathf.Lerp(2f, 9f, moveBlend) + Mathf.Max(0f, stride) * .12f, 0f, 0f), 10f);
        Blend(rightLowerArm, rightLowerArmRest, Quaternion.Euler(riding ? -18f : Mathf.Lerp(2f, 9f, moveBlend) + Mathf.Max(0f, oppositeStride) * .12f, 0f, 0f), 10f);

        float lean = riding ? (tucked ? 34f : wheelie ? -10f : 8f) : Mathf.Lerp(0f, Mathf.Lerp(2f, 7f, runBlend), moveBlend);
        Blend(spine, spineRest, Quaternion.Euler(lean + idle * (1f - moveBlend) * 1.2f, 0f, cycle * moveBlend * 1.5f + idle * (1f - moveBlend)), 7f);
        Blend(chest, chestRest, Quaternion.Euler(lean * .45f + idle * 1.5f, cycle * moveBlend * 1.8f, cycle * moveBlend * 1.1f + idle * .7f), 7f);
        Blend(upperChest, upperChestRest, Quaternion.Euler(idle * .8f * (1f - moveBlend), 0f, 0f), 6f);
        Blend(hips, hipsRest, Quaternion.Euler(riding ? (tucked ? -15f : wheelie ? 6f : -5f) : 0f, 0f, cycle * moveBlend * 1.4f), 7f);
        Blend(head, headRest, Quaternion.Euler(-idle * 1.1f * (1f - moveBlend), 0f, -cycle * moveBlend * 1.2f), 6f);

        if (chest != null)
        {
            Vector3 p = chestPosition;
            p.y += moveBlend > .01f ? Mathf.Abs(Mathf.Sin(gait * 2f)) * Mathf.Lerp(.012f, .026f, runBlend) : idle * .006f;
            chest.localPosition = Vector3.Lerp(chest.localPosition, p, blendSharpness);
        }
        ApplyActionPose();
    }

    void ApplyActionPose()
    {
        if (actionPose == 0) return;
        actionClock += Time.deltaTime;
        float t = Mathf.Clamp01(actionClock / ActionDuration);
        // Solo action animation only; NPC reactions are animation-triggered, with no hitbox or physical contact detection.
        float pulse = Mathf.Sin(t * Mathf.PI);
        float extension = Mathf.Sin(Mathf.Clamp01(t / .62f) * Mathf.PI * .5f);
        if (actionPose == 1)
        {
            Blend(spine, spineRest, Quaternion.Euler(-4f * pulse, 9f * pulse, 0f), 18f);
            Blend(chest, chestRest, Quaternion.Euler(-2f * pulse, 7f * pulse, 0f), 18f);
            Blend(rightUpperArm, rightUpperArmRest, Quaternion.Euler(-18f * pulse, 0f, -48f * extension), 22f);
            Blend(rightLowerArm, rightLowerArmRest, Quaternion.Euler(-82f * extension + 8f * pulse, 0f, 0f), 22f);
            Blend(leftUpperArm, leftUpperArmRest, Quaternion.Euler(0f, 0f, 18f * pulse), 16f);
        }
        else
        {
            Blend(spine, spineRest, Quaternion.Euler(-9f * pulse, -5f * pulse, 0f), 18f);
            Blend(chest, chestRest, Quaternion.Euler(-4f * pulse, -3f * pulse, 0f), 18f);
            Blend(leftUpperLeg, leftUpperLegRest, Quaternion.Euler(48f * extension, 0f, -3f * pulse), 22f);
            Blend(leftLowerLeg, leftLowerLegRest, Quaternion.Euler(-54f * extension, 0f, 0f), 22f);
            Blend(leftUpperArm, leftUpperArmRest, Quaternion.Euler(-12f * pulse, 0f, 26f * pulse), 18f);
            Blend(rightUpperArm, rightUpperArmRest, Quaternion.Euler(-10f * pulse, 0f, -16f * pulse), 18f);
        }
        if (actionClock >= ActionDuration)
        {
            actionPose = 0;
            actionClock = 0f;
        }
    }

    void Blend(Transform bone, Quaternion rest, Quaternion offset, float sharpness)
    {
        if (bone != null) bone.localRotation = Quaternion.Slerp(bone.localRotation, rest * offset, Time.deltaTime * sharpness);
    }
}
