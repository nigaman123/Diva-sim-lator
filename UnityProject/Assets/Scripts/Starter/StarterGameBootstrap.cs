using UnityEngine;

public sealed class StarterGameBootstrap : MonoBehaviour
{
    const string ModelPath = "Kenney/Models/character-medium";
    const string SkinPath = "Kenney/Skins/adventurer";
    const string IdlePath = "Kenney/Animations/idle";
    const string WalkPath = "Kenney/Animations/walk";
    const string RunPath = "Kenney/Animations/run";

    void Start()
    {
        if (FindObjectOfType<NeighborhoodGameManager>() == null)
            gameObject.AddComponent<NeighborhoodGameManager>();
        BuildGround();
        BuildLight();
        GameObject player = BuildPlayer();
        BuildCamera(player.transform, player.GetComponent<ThirdPersonController>());
        BuildNpcs();
        BuildMobileHud(player.GetComponent<ThirdPersonController>());
    }

    void BuildGround()
    {
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Starter Ground";
        ground.transform.localScale = new Vector3(12f, 1f, 12f);
        ground.GetComponent<Renderer>().material = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        ground.GetComponent<Renderer>().material.color = new Color(0.29f, 0.36f, 0.31f);
    }

    void BuildLight()
    {
        RenderSettings.ambientLight = new Color(0.62f, 0.66f, 0.72f);
        GameObject sun = new GameObject("Directional Light");
        sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
        Light light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
    }

    GameObject BuildPlayer()
    {
        GameObject root = new GameObject("Player");
        root.transform.position = new Vector3(0f, 0.12f, 0f);
        CharacterController cc = root.AddComponent<CharacterController>();
        cc.height = 1.75f; cc.radius = 0.32f; cc.center = new Vector3(0f, 0.9f, 0f);
        GameObject model = LoadCharacter(ModelPath, SkinPath, root.transform);
        if (model != null)
        {
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            Animation anim = model.GetComponent<Animation>();
            if (anim == null) anim = model.AddComponent<Animation>();
            AddClip(anim, IdlePath, "idle");
            AddClip(anim, WalkPath, "walk");
            AddClip(anim, RunPath, "run");
            if (anim["idle"] != null) anim.Play("idle");
        }
        else Debug.LogError("Kenney character model missing. Import the Kenney pack into Assets/Resources/Kenney first.");
        ThirdPersonController controller = root.AddComponent<ThirdPersonController>();
        controller.SendMessage("SetVisualRoot", model, SendMessageOptions.DontRequireReceiver);
        return root;
    }

    GameObject LoadCharacter(string modelPath, string skinPath, Transform parent)
    {
        GameObject prefab = Resources.Load<GameObject>(modelPath);
        if (prefab == null) return null;
        GameObject instance = Instantiate(prefab, parent);
        Texture2D skin = Resources.Load<Texture2D>(skinPath);
        if (skin != null)
            foreach (Renderer r in instance.GetComponentsInChildren<Renderer>())
                foreach (Material m in r.materials) if (m != null) m.mainTexture = skin;
        return instance;
    }

    void AddClip(Animation anim, string path, string clipName)
    {
        AnimationClip clip = Resources.Load<AnimationClip>(path);
        if (clip == null)
        {
            GameObject source = Resources.Load<GameObject>(path);
            Animation sourceAnimation = source != null ? source.GetComponent<Animation>() : null;
            if (sourceAnimation != null) clip = sourceAnimation.clip;
        }
        if (clip != null) anim.AddClip(clip, clipName);
    }

    void BuildCamera(Transform player, ThirdPersonController controller)
    {
        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 62f;
        cameraObject.AddComponent<AudioListener>();
        OrbitFollowCamera orbit = cameraObject.AddComponent<OrbitFollowCamera>();
        orbit.SetTarget(player);
        controller.SetCamera(cameraObject.transform);
    }

    void BuildNpcs()
    {
        string[] models = { "Kenney/Models/character-small", "Kenney/Models/character-large", "Kenney/Models/character-feminine" };
        string[] skins = { "Kenney/Skins/skater-masculine", "Kenney/Skins/criminal-masculine", "Kenney/Skins/cyborg-feminine" };
        Vector3[] positions = { new Vector3(3f, 0f, 2f), new Vector3(-3f, 0f, 3f), new Vector3(2f, 0f, -3f) };
        string[] names = { "Kahveci Rüstem", "Bakkal Cemil", "Tamirci İsmail" };
        string[] ids = { "kahveci_teslimat", "bakkal_paket", "tamirci_parca" };
        string[] descriptions = {
            "Kahvehaneye gereken malzemeyi alıp getir.",
            "Bakkalın sipariş paketini alıp geri getir.",
            "Tamirci için yedek parçayı bulup getir."
        };
        for (int i = 0; i < models.Length; i++)
        {
            GameObject npc = LoadCharacter(models[i], skins[i], transform);
            if (npc == null) continue;
            npc.name = names[i];
            npc.transform.position = positions[i];
            SphereCollider trigger = npc.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 2.5f;
            QuestNpc questNpc = npc.AddComponent<QuestNpc>();
            questNpc.Configure(ids[i], names[i], descriptions[i], "Görev eşyasını alıp geri getir.", 150 + i * 50, 10 + i * 5);

            GameObject pickup = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pickup.name = "Görev Eşyası - " + names[i];
            pickup.transform.position = positions[i] + new Vector3(2.2f, 0.35f, 2.2f);
            pickup.transform.localScale = new Vector3(0.45f, 0.45f, 0.45f);
            QuestPickup questPickup = pickup.AddComponent<QuestPickup>();
            questPickup.Configure(ids[i]);
            Renderer itemRenderer = pickup.GetComponent<Renderer>();
            itemRenderer.material.color = new Color(0.85f, 0.62f, 0.22f);
        }
    }

    void BuildMobileHud(ThirdPersonController player)
    {
        GameObject hud = new GameObject("Mobile Controls");
        hud.AddComponent<StarterMobileHud>().SetPlayer(player);
    }
}
