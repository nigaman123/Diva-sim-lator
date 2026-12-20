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

    public void Initialize(Animator source, bool addStarterOutfit = true)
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
        if (addStarterOutfit) BuildStarterOutfit();
    }

    void BuildStarterOutfit()
    {
        // Smooth, low-cost wearable meshes are attached to the imported skeleton.
        // They provide a clothed starter look and can later be replaced by shop items.
        Material hoodie = MakeMaterial(new Color(.055f, .065f, .08f));
        Material trousers = MakeMaterial(new Color(.075f, .085f, .10f));
        Material shoes = MakeMaterial(new Color(.82f, .84f, .86f));
        Material hair = MakeMaterial(new Color(.025f, .018f, .015f));
        Material stripe = MakeMaterial(new Color(.78f, .80f, .82f));
        Material bag = MakeMaterial(new Color(.12f, .13f, .15f));
        AddWearableCapsule(chest != null ? chest : spine, "Keko dark tracksuit jacket", new Vector3(0f, -.02f, 0f), new Vector3(.53f, .37f, .35f), hoodie);
        AddWearableCapsule(leftUpperLeg, "Keko left tracksuit pants", new Vector3(0f, -.13f, 0f), new Vector3(.20f, .39f, .21f), trousers);
        AddWearableCapsule(rightUpperLeg, "Keko right tracksuit pants", new Vector3(0f, -.13f, 0f), new Vector3(.20f, .39f, .21f), trousers);
        AddWearableCapsule(leftUpperArm, "Keko left jacket sleeve", new Vector3(0f, -.10f, 0f), new Vector3(.16f, .31f, .17f), hoodie);
        AddWearableCapsule(rightUpperArm, "Keko right jacket sleeve", new Vector3(0f, -.10f, 0f), new Vector3(.16f, .31f, .17f), hoodie);
        AddWearableCapsule(leftLowerArm, "Keko left sleeve cuff", new Vector3(0f, -.10f, 0f), new Vector3(.13f, .25f, .14f), hoodie);
        AddWearableCapsule(rightLowerArm, "Keko right sleeve cuff", new Vector3(0f, -.10f, 0f), new Vector3(.13f, .25f, .14f), hoodie);
        // Three light stripes on both sleeves complete the requested tracksuit styling.
        for (int stripeIndex = -1; stripeIndex <= 1; stripeIndex++)
        {
            float stripeX = stripeIndex * .052f;
            AddWearableCapsule(leftUpperArm, "Keko left sleeve stripe " + stripeIndex,
                new Vector3(stripeX, -.10f, .145f), new Vector3(.018f, .285f, .018f), stripe);
            AddWearableCapsule(rightUpperArm, "Keko right sleeve stripe " + stripeIndex,
                new Vector3(stripeX, -.10f, .145f), new Vector3(.018f, .285f, .018f), stripe);
            AddWearableCapsule(leftLowerArm, "Keko left cuff stripe " + stripeIndex,
                new Vector3(stripeX * .82f, -.10f, .12f), new Vector3(.015f, .22f, .015f), stripe);
            AddWearableCapsule(rightLowerArm, "Keko right cuff stripe " + stripeIndex,
                new Vector3(stripeX * .82f, -.10f, .12f), new Vector3(.015f, .22f, .015f), stripe);
        }
        AddWearableCapsule(leftUpperLeg, "Keko left trouser stripe", new Vector3(-.105f, -.12f, .015f), new Vector3(.035f, .34f, .035f), stripe);
        AddWearableCapsule(rightUpperLeg, "Keko right trouser stripe", new Vector3(.105f, -.12f, .015f), new Vector3(.035f, .34f, .035f), stripe);
        AddWearableSphere(leftFoot, "Keko left sneaker", new Vector3(0f, -.025f, .07f), new Vector3(.17f, .12f, .27f), shoes);
        AddWearableSphere(rightFoot, "Keko right sneaker", new Vector3(0f, -.025f, .07f), new Vector3(.17f, .12f, .27f), shoes);
        AddWearableSphere(head, "Keko short dark hair", new Vector3(0f, .12f, 0f), new Vector3(.245f, .13f, .25f), hair);
        AddWearableSphere(head, "Keko black cap crown", new Vector3(0f, .205f, -.005f), new Vector3(.25f, .095f, .25f), hoodie);
        AddWearableCapsule(head, "Keko cap brim", new Vector3(0f, .15f, .17f), new Vector3(.23f, .035f, .12f), hoodie);
        AddWearableSphere(chest, "Keko crossbody bag", new Vector3(.30f, -.22f, .13f), new Vector3(.16f, .22f, .10f), bag);
        AddWearableCapsuleRotated(chest, "Keko crossbody shoulder strap", new Vector3(.12f, -.03f, .205f),
            new Vector3(.035f, .43f, .035f), bag, Quaternion.Euler(0f, 0f, -32f));
        AddWearableBox(chest, "Keko jacket front zipper", new Vector3(0f, -.015f, .185f),
            new Vector3(.018f, .31f, .018f), stripe);
        AddWearableBox(chest, "Keko jacket chest pocket", new Vector3(-.20f, -.10f, .17f),
            new Vector3(.12f, .09f, .025f), trousers);
        AddWearableBox(leftFoot, "Keko left sneaker sole", new Vector3(0f, -.09f, .07f),
            new Vector3(.18f, .035f, .27f), stripe);
        AddWearableBox(rightFoot, "Keko right sneaker sole", new Vector3(0f, -.09f, .07f),
            new Vector3(.18f, .035f, .27f), stripe);
        AddWearableSphere(head, "Keko left hair side", new Vector3(-.17f, .015f, 0f), new Vector3(.09f, .15f, .12f), hair);
        AddWearableSphere(head, "Keko right hair side", new Vector3(.17f, .015f, 0f), new Vector3(.09f, .15f, .12f), hair);
    }

    Material MakeMaterial(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        Material material = new Material(shader);
        material.color = color;
        return material;
    }

    void AddWearableCapsule(Transform bone, string itemName, Vector3 position, Vector3 scale, Material material)
    {
        if (bone == null) return;
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        item.name = itemName;
        item.transform.SetParent(bone, false);
        item.transform.localPosition = position;
        item.transform.localRotation = Quaternion.identity;
        item.transform.localScale = scale;
        Collider collider = item.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
    }

    void AddWearableSphere(Transform bone, string itemName, Vector3 position, Vector3 scale, Material material)
    {
        if (bone == null) return;
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        item.name = itemName;
        item.transform.SetParent(bone, false);
        item.transform.localPosition = position;
        item.transform.localRotation = Quaternion.identity;
        item.transform.localScale = scale;
        Collider collider = item.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
    }

    void AddWearableCapsuleRotated(Transform bone, string itemName, Vector3 position, Vector3 scale, Material material, Quaternion rotation)
    {
        if (bone == null) return;
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        item.name = itemName;
        item.transform.SetParent(bone, false);
        item.transform.localPosition = position;
        item.transform.localRotation = rotation;
        item.transform.localScale = scale;
        Collider collider = item.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
    }

    void AddWearableBox(Transform bone, string itemName, Vector3 position, Vector3 scale, Material material)
    {
        if (bone == null) return;
        GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
        item.name = itemName;
        item.transform.SetParent(bone, false);
        item.transform.localPosition = position;
        item.transform.localRotation = Quaternion.identity;
        item.transform.localScale = scale;
        Collider collider = item.GetComponent<Collider>();
        if (collider != null) Destroy(collider);
        Renderer renderer = item.GetComponent<Renderer>();
        if (renderer != null) renderer.sharedMaterial = material;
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
        float idle = Mathf.Sin(Time.time * 1.65f);
        float armSwing = riding ? -24f : 0f;
        float blendSharpness = 1f - Mathf.Exp(-Time.deltaTime * 11f);

        Blend(leftUpperLeg, leftUpperLegRest, Quaternion.Euler(stride, 0f, 0f), 11f);
        Blend(rightUpperLeg, rightUpperLegRest, Quaternion.Euler(oppositeStride, 0f, 0f), 11f);
        Blend(leftLowerLeg, leftLowerLegRest, Quaternion.Euler(kneeLeft, 0f, 0f), 12f);
        Blend(rightLowerLeg, rightLowerLegRest, Quaternion.Euler(kneeRight, 0f, 0f), 12f);
        Blend(leftFoot, leftFootRest, Quaternion.Euler(-Mathf.Max(0f, stride) * .34f + Mathf.Max(0f, -stride) * .12f, 0f, 0f), 10f);
        Blend(rightFoot, rightFootRest, Quaternion.Euler(-Mathf.Max(0f, oppositeStride) * .34f + Mathf.Max(0f, -oppositeStride) * .12f, 0f, 0f), 10f);

        Blend(leftUpperArm, leftUpperArmRest, Quaternion.Euler(-stride * .62f + armSwing, 0f, riding ? -8f : 0f), 11f);
        Blend(rightUpperArm, rightUpperArmRest, Quaternion.Euler(-oppositeStride * .62f + armSwing, 0f, riding ? 8f : 0f), 11f);
        Blend(leftLowerArm, leftLowerArmRest, Quaternion.Euler(riding ? -18f : Mathf.Lerp(2f, 9f, moveBlend), 0f, 0f), 10f);
        Blend(rightLowerArm, rightLowerArmRest, Quaternion.Euler(riding ? -18f : Mathf.Lerp(2f, 9f, moveBlend), 0f, 0f), 10f);

        float lean = riding ? (tucked ? 34f : wheelie ? -10f : 8f) : Mathf.Lerp(0f, Mathf.Lerp(2f, 7f, runBlend), moveBlend);
        Blend(spine, spineRest, Quaternion.Euler(lean + idle * (1f - moveBlend) * 1.2f, 0f, cycle * moveBlend * 1.5f + idle * (1f - moveBlend)), 7f);
        Blend(chest, chestRest, Quaternion.Euler(lean * .45f + idle * 1.5f, 0f, cycle * moveBlend * 1.1f + idle * .7f), 7f);
        Blend(upperChest, upperChestRest, Quaternion.Euler(idle * .8f * (1f - moveBlend), 0f, 0f), 6f);
        Blend(hips, hipsRest, Quaternion.Euler(riding ? (tucked ? -15f : wheelie ? 6f : -5f) : 0f, 0f, cycle * moveBlend * 1.4f), 7f);
        Blend(head, headRest, Quaternion.Euler(-idle * 1.1f * (1f - moveBlend), 0f, -cycle * moveBlend * 1.2f), 6f);

        if (chest != null)
        {
            Vector3 p = chestPosition;
            p.y += moveBlend > .01f ? Mathf.Abs(Mathf.Sin(gait * 2f)) * Mathf.Lerp(.012f, .026f, runBlend) : idle * .006f;
            chest.localPosition = Vector3.Lerp(chest.localPosition, p, blendSharpness);
        }
    }

    void Blend(Transform bone, Quaternion rest, Quaternion offset, float sharpness)
    {
        if (bone != null) bone.localRotation = Quaternion.Slerp(bone.localRotation, rest * offset, Time.deltaTime * sharpness);
    }
}
