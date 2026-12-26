using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-100)]
public sealed class BickinSahne : MonoBehaviour
{
    const string PlayerModel = "Kenney/Models/character-medium";
    const string PlayerSkin = "Kenney/Skins/adventurer";
    const string Idle = "Kenney/Animations/idle";
    const string Walk = "Kenney/Animations/walk";
    const string Run = "Kenney/Animations/run";

    void Start()
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Application.targetFrameRate = 60;
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("UI EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        BuildGround();
        BuildLighting();
        var manager = new GameObject("Bickin Game Manager");
        manager.AddComponent<NeighborhoodGameManager>();

        GameObject player = BuildCharacter("Player", PlayerModel, PlayerSkin, new Vector3(0f, 0.05f, 0f));
        if (player == null) { Debug.LogError("Bickin: Kenney player model not found in Resources."); return; }
        player.tag = "Player";
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.75f; cc.radius = 0.32f; cc.center = new Vector3(0f, 0.88f, 0f);
        var movement = player.AddComponent<ThirdPersonController>();
        movement.SetVisualRoot(player.transform.GetChild(0).gameObject);

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 62f;
        cameraObject.AddComponent<AudioListener>();
        var orbit = cameraObject.AddComponent<OrbitFollowCamera>();
        orbit.SetTarget(player.transform);
        movement.SetCamera(cameraObject.transform);

        BuildEsnaflar();
        new GameObject("Mobile Controls").AddComponent<StarterMobileHud>().SetPlayer(movement);
        player.AddComponent<BickinOyun>();
    }

    void BuildGround()
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Mahalle Zemini";
        ground.transform.localScale = new Vector3(12f, 1f, 12f);
        var renderer = ground.GetComponent<Renderer>();
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader != null) renderer.material = new Material(shader);
        if (renderer.material != null) renderer.material.color = new Color(0.30f, 0.36f, 0.32f);
    }

    void BuildLighting()
    {
        RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.72f);
        var sun = new GameObject("Gunes");
        sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        var light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        light.shadows = LightShadows.Soft;
        QualitySettings.shadowDistance = 65f;
    }

    GameObject BuildCharacter(string objectName, string modelPath, string skinPath, Vector3 position)
    {
        var prefab = Resources.Load<GameObject>(modelPath);
        if (prefab == null) return null;
        var root = new GameObject(objectName);
        root.transform.position = position;
        var model = Instantiate(prefab, root.transform, false);
        model.name = objectName + " Model";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;

        var skin = Resources.Load<Texture2D>(skinPath);
        if (skin != null)
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                foreach (var material in renderer.materials)
                    if (material != null) material.mainTexture = skin;

        var animation = model.GetComponent<Animation>();
        if (animation == null) animation = model.AddComponent<Animation>();
        AddAnimation(animation, Idle, "idle");
        AddAnimation(animation, Walk, "walk");
        AddAnimation(animation, Run, "run");
        if (animation["idle"] != null) animation.Play("idle");
        return root;
    }

    void AddAnimation(Animation target, string resourcePath, string clipName)
    {
        var clip = Resources.Load<AnimationClip>(resourcePath);
        if (clip == null)
        {
            var source = Resources.Load<GameObject>(resourcePath);
            var sourceAnimation = source != null ? source.GetComponent<Animation>() : null;
            if (sourceAnimation != null) clip = sourceAnimation.clip;
        }
        if (clip != null && target[clipName] == null) target.AddClip(clip, clipName);
    }

    void BuildEsnaflar()
    {
        string[] models = { "Kenney/Models/character-small", "Kenney/Models/character-large", "Kenney/Models/character-feminine" };
        string[] skins = { "Kenney/Skins/skater-masculine", "Kenney/Skins/criminal-masculine", "Kenney/Skins/cyborg-feminine" };
        string[] names = { "NPC Esnaf Kahveci Rüstem", "NPC Esnaf Bakkal Cemil", "NPC Esnaf Tamirci İsmail" };
        string[] ids = { "kahveci_teslimat", "bakkal_paket", "tamirci_parca" };
        string[] descriptions = {
            "Kahvehaneye gereken malzemeyi alıp getir.",
            "Bakkalın sipariş paketini alıp geri getir.",
            "Tamirci için yedek parçayı bulup getir."
        };
        Vector3[] positions = { new Vector3(3f, 0f, 2f), new Vector3(-3f, 0f, 3f), new Vector3(2f, 0f, -3f) };
        for (int i = 0; i < models.Length; i++)
        {
            var npc = BuildCharacter(names[i], models[i], skins[i], positions[i]);
            if (npc == null) { Debug.LogError("Bickin: NPC model missing: " + models[i]); continue; }
            var trigger = npc.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 2.5f;
            npc.AddComponent<QuestNpc>().Configure(ids[i], names[i], descriptions[i],
                "Görev eşyasını alıp geri getir.", 150 + i * 50, 10 + i * 5);
            npc.AddComponent<BickinDukkan>().Kur(names[i]);

            var pickup = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pickup.name = "Görev Eşyası - " + names[i];
            pickup.transform.position = positions[i] + new Vector3(2.2f, 0.35f, 2.2f);
            pickup.transform.localScale = Vector3.one * 0.45f;
            pickup.AddComponent<QuestPickup>().Configure(ids[i]);
            pickup.GetComponent<Renderer>().material.color = new Color(0.85f, 0.62f, 0.22f);
        }
    }
}
