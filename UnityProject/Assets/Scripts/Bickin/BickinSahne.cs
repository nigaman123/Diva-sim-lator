using UnityEngine;
using UnityEngine.EventSystems;

[DefaultExecutionOrder(-100)]
public sealed class BickinSahne : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void EnsureRuntimeBootstrap()
    {
        if (FindFirstObjectByType<BickinSahne>() != null) return;
        var bootstrap = new GameObject("Bickin Scene Bootstrap");
        DontDestroyOnLoad(bootstrap);
        bootstrap.AddComponent<BickinSahne>();
        Debug.Log("Bickin bootstrap: BickinSahne ilk sahne yüklenince otomatik başlatıldı.");
    }

    const string PlayerModel = "Kenney/Models/character-medium";
    const string PlayerSkin = "Kenney/Skins/adventurer";
    const string Idle = "Kenney/Animations/idle";
    const string Walk = "Kenney/Animations/walk";
    const string Run = "Kenney/Animations/run";
    const string Jump = "Kenney/Animations/jump";
    const string Talk = "Kenney/Animations/talk";
    const string Punch = "Kenney/Animations/punch";

    void Start()
    {
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = true;
        Screen.autorotateToLandscapeRight = true;
        Screen.orientation = ScreenOrientation.AutoRotation;
        Application.targetFrameRate = 60;
        Debug.Log("Bickin boot: yatay ekran ayarları uygulandı.");
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("UI EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        foreach (var legacy in FindObjectsByType<StarterGameBootstrap>(FindObjectsSortMode.None)) legacy.enabled = false;
        foreach (var oldCamera in FindObjectsByType<OrbitFollowCamera>(FindObjectsSortMode.None)) oldCamera.enabled = false;
        // Eski sahneden kalan kameraları kapat; bu sahnede tek aktif kamera oluşturulacak.
        foreach (var existingCamera in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            existingCamera.enabled = false;
            var oldListener = existingCamera.GetComponent<AudioListener>();
            if (oldListener != null) oldListener.enabled = false;
        }
        BuildGround();
        BuildCity();
        BuildLighting();
        var manager = new GameObject("Bickin Game Manager");
        manager.AddComponent<NeighborhoodGameManager>();

        // Şehir prefabındaki ana kuzey-güney yolunun açık orta şeridi.
        Vector3 spawnPoint = new Vector3(0f, 0.03f, 0f);
        GameObject player = BuildCharacter("Player", PlayerModel, PlayerSkin, spawnPoint);
        if (player == null) { Debug.LogError("Bickin: Kenney player model not found in Resources."); return; }
        player.tag = "Player";
        ScaleCharacterToHeight(player.transform.GetChild(0), 1.8f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.32f; cc.center = new Vector3(0f, 0.9f, 0f);
        var movement = player.AddComponent<ThirdPersonController>();
        movement.SetVisualRoot(player.transform.GetChild(0).gameObject);

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>();
        camera.fieldOfView = 62f;
        cameraObject.AddComponent<AudioListener>();
        var orbit = cameraObject.AddComponent<OrbitFollowCamera>();
        orbit.SetTarget(player.transform);
        orbit.Configure(5f, 1.28f, 20f);
        movement.SetCamera(cameraObject.transform);
        cameraObject.transform.position = player.transform.position + new Vector3(-0.18f, 2.9f, -4.6f);
        cameraObject.transform.LookAt(player.transform.position + Vector3.up * 1.28f);
        Debug.Log("Bickin spawn: açık ana yol üzerinde " + spawnPoint + "; kamera hedefi göğüs hizası, mesafe=5m, pitch=20 derece, SphereCast açık.");

        BuildEsnaflar();
        new GameObject("Mobile Controls").AddComponent<StarterMobileHud>().SetPlayer(movement);
        player.AddComponent<BickinOyun>();
        Debug.Log("Bickin boot: Player bulundu ve oluşturuldu; BickinOyun=" + player.GetComponent<BickinOyun>().enabled + "; HUD=" + (FindFirstObjectByType<StarterMobileHud>() != null) + "; kamera tek OrbitFollowCamera ile yönetiliyor.");
    }


    void BuildCity()
    {
        GameObject cityPrefab = Resources.Load<GameObject>("BickinCity/City");
        if (cityPrefab != null)
        {
            Instantiate(cityPrefab, Vector3.zero, Quaternion.identity);
            Debug.Log("Bickin city: Downtown City prefab sahneye eklendi.");
        }
        else Debug.LogError("Bickin city: Resources/BickinCity/City.prefab bulunamadı.");
    }

    void ScaleCharacterToHeight(Transform model, float targetHeight)
    {
        if (model == null) return;
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) return;
        Bounds bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        float currentHeight = bounds.size.y;
        if (currentHeight <= 0.001f) return;
        model.localScale *= targetHeight / currentHeight;
        renderers = model.GetComponentsInChildren<Renderer>(true);
        bounds = renderers[0].bounds;
        foreach (var r in renderers) bounds.Encapsulate(r.bounds);
        model.position += Vector3.up * (model.position.y - bounds.min.y);
        Debug.Log("Bickin player model scale: targetHeight=" + targetHeight.ToString("F2") + "m; feet aligned.");
    }

    void BuildGround()
    {
        if (Resources.Load<GameObject>("BickinCity/City") != null) return;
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
        AddAnimation(animation, Jump, "jump");
        AddAnimation(animation, Talk, "talk");
        AddAnimation(animation, Punch, "punch");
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
        string[] names = { "Cay Ocagi Esnaf Rüstem", "Bakkal Esnaf Cemil", "Tamirci Esnaf İsmail" };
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

        // Gezen NPC'ler esnaf değildir; görev/ödül sistemi bunları esnaf olarak görmez.
        string[] gezginAdlari = { "NPC Mahalleli 1", "NPC Mahalleli 2", "NPC Mahalleli 3" };
        string[] gezginModeller = { "Kenney/Models/character-medium", "Kenney/Models/character-small", "Kenney/Models/character-large" };
        string[] gezginKostumleri = { "Kenney/Skins/adventurer", "Kenney/Skins/skater-masculine", "Kenney/Skins/criminal-masculine" };
        Vector3[] gezginKonumlari = { new Vector3(-5f, 0f, -2f), new Vector3(5f, 0f, 4f), new Vector3(-4f, 0f, 5f) };
        for (int i = 0; i < gezginAdlari.Length; i++)
        {
            var gezgin = BuildCharacter(gezginAdlari[i], gezginModeller[i], gezginKostumleri[i], gezginKonumlari[i]);
            if (gezgin != null) gezgin.AddComponent<BickinGezgin>();
        }
    }
}

public sealed class BickinGezgin : MonoBehaviour
{
    Vector3 hedef;
    float bekleme;
    Animation anim;

    void Start()
    {
        hedef = transform.position + new Vector3(2f, 0f, 1.5f);
        anim = GetComponentInChildren<Animation>(true);
    }

    void Update()
    {
        Vector3 fark = hedef - transform.position;
        fark.y = 0f;
        if (fark.sqrMagnitude < 0.3f || bekleme <= 0f)
        {
            if (fark.sqrMagnitude < 0.3f)
            {
                hedef = transform.position + new Vector3(Random.Range(-3f, 3f), 0f, Random.Range(-3f, 3f));
                hedef.x = Mathf.Clamp(hedef.x, -12f, 12f);
                hedef.z = Mathf.Clamp(hedef.z, -12f, 12f);
                bekleme = Random.Range(2f, 5f);
            }
        }
        bekleme -= Time.deltaTime;
        fark = hedef - transform.position;
        fark.y = 0f;
        if (fark.sqrMagnitude > 0.1f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(fark), 4f * Time.deltaTime);
            transform.position += transform.forward * (1.1f * Time.deltaTime);
            if (anim != null && anim["walk"] != null && !anim.IsPlaying("walk")) anim.CrossFade("walk", 0.15f);
        }
        else if (anim != null && anim["idle"] != null && !anim.IsPlaying("idle")) anim.CrossFade("idle", 0.15f);
    }
}
