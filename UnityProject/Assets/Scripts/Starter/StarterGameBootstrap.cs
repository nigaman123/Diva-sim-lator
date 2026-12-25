using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class StarterGameBootstrap : MonoBehaviour
{
    const string ModelPath = "Kenney/Models/character-medium";
    const string SkinPath = "Kenney/Skins/adventurer";
    const string IdlePath = "Kenney/Animations/idle";
    const string WalkPath = "Kenney/Animations/walk";
    const string RunPath = "Kenney/Animations/run";

    const string VolumeKey = "BS_MasterVolume";
    const string MuteKey = "BS_Muted";
    Canvas menuCanvas;
    GameObject settingsPanel;
    Slider volumeSlider;
    Button muteButton;
    bool muted;
    float savedVolume = 0.8f;
    bool gameStarted;

    void Start()
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        Application.targetFrameRate = 60;
        if (FindFirstObjectByType<EventSystem>() == null)
            new GameObject("UI EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        savedVolume = PlayerPrefs.GetFloat(VolumeKey, 0.8f);
        muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
        ApplyAudio();
        BuildMainMenu();
    }

    void BuildMainMenu()
    {
        GameObject canvasObject = new GameObject("Main Menu Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        menuCanvas = canvasObject.GetComponent<Canvas>();
        menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        Image background = CreateImage(canvasObject.transform, "Background", new Vector2(0.5f, 0.5f), new Vector2(1920, 1080), new Color(0.055f, 0.075f, 0.10f, 1f));
        background.rectTransform.anchorMin = Vector2.zero;
        background.rectTransform.anchorMax = Vector2.one;
        background.rectTransform.offsetMin = Vector2.zero;
        background.rectTransform.offsetMax = Vector2.zero;

        CreateText(canvasObject.transform, "GameTitle", "BIÇKIN SİMÜLATÖR", 68, new Vector2(0, 260), new Vector2(1100, 130), TextAnchor.MiddleCenter, Color.white);
        CreateText(canvasObject.transform, "Subtitle", "MAHALLE SENİ BEKLİYOR", 25, new Vector2(0, 185), new Vector2(900, 55), TextAnchor.MiddleCenter, new Color(0.78f, 0.83f, 0.87f));

        CreateMenuButton(canvasObject.transform, "OYNA", new Vector2(0, 35), StartGame, new Color(0.12f, 0.48f, 0.30f));
        CreateMenuButton(canvasObject.transform, "AYARLAR", new Vector2(0, -95), OpenSettings, new Color(0.16f, 0.25f, 0.36f));
        CreateMenuButton(canvasObject.transform, "ÇIKIŞ", new Vector2(0, -225), ExitGame, new Color(0.42f, 0.18f, 0.18f));

        settingsPanel = new GameObject("Settings Panel", typeof(RectTransform), typeof(Image));
        settingsPanel.transform.SetParent(canvasObject.transform, false);
        RectTransform panelRect = settingsPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(760, 560);
        panelRect.anchoredPosition = Vector2.zero;
        settingsPanel.GetComponent<Image>().color = new Color(0.08f, 0.11f, 0.15f, 0.98f);
        CreateText(settingsPanel.transform, "SettingsTitle", "AYARLAR", 48, new Vector2(0, 205), new Vector2(650, 80), TextAnchor.MiddleCenter, Color.white);
        CreateText(settingsPanel.transform, "VolumeLabel", "SES SEVİYESİ", 28, new Vector2(-220, 95), new Vector2(300, 60), TextAnchor.MiddleLeft, Color.white);
        volumeSlider = CreateVolumeSlider(settingsPanel.transform);
        muteButton = CreateMenuButton(settingsPanel.transform, muted ? "SESSİZ: AÇIK" : "SESSİZ: KAPALI", new Vector2(0, -45), ToggleMute, new Color(0.22f, 0.30f, 0.40f), new Vector2(440, 82));
        CreateMenuButton(settingsPanel.transform, "GERİ", new Vector2(0, -165), CloseSettings, new Color(0.12f, 0.42f, 0.28f), new Vector2(440, 82));
        settingsPanel.SetActive(false);
    }

    Image CreateImage(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = go.GetComponent<Image>();
        image.color = color;
        return image;
    }

    Text CreateText(Transform parent, string name, string value, int size, Vector2 position, Vector2 dimensions, TextAnchor alignment, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        Text text = go.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.text = value;
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.fontStyle = FontStyle.Bold;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    Button CreateMenuButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action, Color color, Vector2? dimensions = null)
    {
        Image image = CreateImage(parent, "Button_" + label, position, dimensions ?? new Vector2(520, 100), color);
        Button button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(Mathf.Min(1f, color.r + 0.12f), Mathf.Min(1f, color.g + 0.12f), Mathf.Min(1f, color.b + 0.12f), 1f);
        colors.pressedColor = color * 0.8f;
        button.colors = colors;
        button.onClick.AddListener(action);
        CreateText(image.transform, "Label", label, 32, Vector2.zero, dimensions ?? new Vector2(520, 100), TextAnchor.MiddleCenter, Color.white);
        return button;
    }

    Slider CreateVolumeSlider(Transform parent)
    {
        Image background = CreateImage(parent, "VolumeTrack", new Vector2(70, 25), new Vector2(440, 24), new Color(0.22f, 0.27f, 0.32f));
        Image fill = CreateImage(background.transform, "Fill", Vector2.zero, Vector2.zero, new Color(0.20f, 0.68f, 0.42f));
        RectTransform fillRect = fill.rectTransform;
        fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
        Image handle = CreateImage(background.transform, "Handle", Vector2.zero, new Vector2(38, 48), Color.white);
        Slider slider = background.gameObject.AddComponent<Slider>();
        slider.minValue = 0f; slider.maxValue = 1f; slider.value = savedVolume;
        slider.fillRect = fillRect;
        slider.handleRect = handle.rectTransform;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.onValueChanged.AddListener(value =>
        {
            savedVolume = value;
            PlayerPrefs.SetFloat(VolumeKey, savedVolume);
            ApplyAudio();
        });
        return slider;
    }

    void OpenSettings() { settingsPanel.SetActive(true); if (volumeSlider != null) volumeSlider.value = savedVolume; }
    void CloseSettings() { settingsPanel.SetActive(false); }
    void ToggleMute()
    {
        muted = !muted;
        PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
        if (muteButton != null)
        {
            Text label = muteButton.GetComponentInChildren<Text>();
            if (label != null) label.text = muted ? "SESSİZ: AÇIK" : "SESSİZ: KAPALI";
        }
        ApplyAudio();
    }
    void ApplyAudio() { AudioListener.volume = muted ? 0f : savedVolume; }
    void ExitGame() { Application.Quit(); }

    void StartGame()
    {
        if (gameStarted) return;
        gameStarted = true;
        Destroy(menuCanvas.gameObject);
        if (FindFirstObjectByType<NeighborhoodGameManager>() == null)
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
        root.tag = "Player";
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
