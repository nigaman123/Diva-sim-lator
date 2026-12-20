using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mobile inventory and a small animated 33-bead tasbih held by the imported player's
/// right hand. The flag texture is generated with the correct Turkish flag layout.
/// </summary>
[DisallowMultipleComponent]
public sealed class KekoTasbihInventory : MonoBehaviour
{
    Transform playerRoot;
    Animator animator;
    Transform rightHand;
    Transform tasbihRoot;
    Transform swingPivot;
    Button inventoryButton;
    Button takeButton;
    Button shakeButton;
    GameObject panel;
    Text statusText;
    bool isHeld;
    bool isShaking;
    Quaternion baseTasbihRotation = Quaternion.identity;
    float shakeClock;
    const int BeadCount = 33;

    public void Initialize(Transform player)
    {
        playerRoot = player;
        if (playerRoot == null)
        {
            Debug.LogError("Tasbih inventory: player root is missing.");
            enabled = false;
            return;
        }

        animator = playerRoot.GetComponentInChildren<Animator>(true);
        if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
        {
            Debug.LogError("Tasbih inventory: a valid imported Humanoid Avatar is required.");
            enabled = false;
            return;
        }

        rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        if (rightHand == null)
        {
            Debug.LogError("Tasbih inventory: the imported character has no RightHand bone.");
            enabled = false;
            return;
        }

        BuildTasbih();
        BuildInventoryUi();
        SetHeld(false);
    }

    void BuildTasbih()
    {
        GameObject root = new GameObject("Tasbih - 33 wooden beads and Turkish flag");
        tasbihRoot = root.transform;
        tasbihRoot.SetParent(rightHand, false);
        tasbihRoot.localPosition = new Vector3(.025f, -.025f, .045f);
        tasbihRoot.localRotation = Quaternion.Euler(28f, 0f, 12f);
        baseTasbihRotation = tasbihRoot.localRotation;
        tasbihRoot.localScale = Vector3.one * .72f;

        GameObject loop = new GameObject("Tasbih swing loop");
        swingPivot = loop.transform;
        swingPivot.SetParent(tasbihRoot, false);
        swingPivot.localPosition = Vector3.zero;

        Material beadMaterial = MakeMaterial(new Color(.24f, .105f, .045f));
        Material separatorMaterial = MakeMaterial(new Color(.78f, .56f, .25f));
        Material threadMaterial = MakeMaterial(new Color(.13f, .075f, .04f));

        for (int i = 0; i < BeadCount; i++)
        {
            float angle = (Mathf.PI * 2f * i) / BeadCount;
            Vector3 p = new Vector3(Mathf.Cos(angle) * .105f, Mathf.Sin(angle) * .105f, 0f);
            GameObject bead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bead.name = "Tasbih bead " + (i + 1).ToString("00");
            bead.transform.SetParent(swingPivot, false);
            bead.transform.localPosition = p;
            bead.transform.localScale = Vector3.one * ((i % 11 == 0) ? .034f : .027f);
            Renderer renderer = bead.GetComponent<Renderer>();
            renderer.sharedMaterial = (i % 11 == 0) ? separatorMaterial : beadMaterial;
            Collider collider = bead.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
        }

        GameObject imamBead = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        imamBead.name = "Tasbih imam bead";
        imamBead.transform.SetParent(swingPivot, false);
        imamBead.transform.localPosition = new Vector3(0f, -.135f, 0f);
        imamBead.transform.localScale = new Vector3(.045f, .06f, .045f);
        imamBead.GetComponent<Renderer>().sharedMaterial = separatorMaterial;
        Collider imamCollider = imamBead.GetComponent<Collider>();
        if (imamCollider != null) Destroy(imamCollider);

        GameObject tassel = new GameObject("Tasbih silk tassel");
        tassel.transform.SetParent(swingPivot, false);
        tassel.transform.localPosition = new Vector3(0f, -.19f, 0f);
        for (int i = 0; i < 7; i++)
        {
            float a = i * Mathf.PI * 2f / 7f;
            GameObject strand = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            strand.name = "Silk tassel strand " + i;
            strand.transform.SetParent(tassel.transform, false);
            strand.transform.localPosition = new Vector3(Mathf.Cos(a) * .018f, -.055f, Mathf.Sin(a) * .018f);
            strand.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Cos(a) * 8f);
            strand.transform.localScale = new Vector3(.006f, .06f, .006f);
            strand.GetComponent<Renderer>().sharedMaterial = threadMaterial;
            Collider strandCollider = strand.GetComponent<Collider>();
            if (strandCollider != null) Destroy(strandCollider);
        }

        GameObject flag = GameObject.CreatePrimitive(PrimitiveType.Quad);
        flag.name = "Clearly visible Turkish flag at tasbih end";
        flag.transform.SetParent(tassel.transform, false);
        flag.transform.localPosition = new Vector3(0f, -.15f, .012f);
        flag.transform.localRotation = Quaternion.Euler(0f, 0f, -8f);
        flag.transform.localScale = new Vector3(.19f, .12f, 1f);
        Collider flagCollider = flag.GetComponent<Collider>();
        if (flagCollider != null) Destroy(flagCollider);
        Texture2D flagTexture = CreateTurkishFlagTexture();
        Shader flagShader = Shader.Find("Unlit/Texture");
        if (flagShader == null) flagShader = Shader.Find("Sprites/Default");
        Material flagMaterial = flagShader != null ? new Material(flagShader) : MakeMaterial(Color.white);
        if (flagMaterial.HasProperty("_MainTex")) flagMaterial.SetTexture("_MainTex", flagTexture);
        flagMaterial.mainTexture = flagTexture;
        flag.GetComponent<Renderer>().sharedMaterial = flagMaterial;
    }

    Texture2D CreateTurkishFlagTexture()
    {
        const int width = 256;
        const int height = 160;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = "Turkish flag - red field white crescent and star";
        texture.filterMode = FilterMode.Bilinear;
        Color red = new Color(.89f, .035f, .055f, 1f);
        Color white = Color.white;
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = red;

        Vector2 crescentCenter = new Vector2(91f, 80f);
        Vector2 cutoutCenter = new Vector2(111f, 80f);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (Vector2.Distance(new Vector2(x, y), crescentCenter) < 48f &&
                Vector2.Distance(new Vector2(x, y), cutoutCenter) > 38f)
                pixels[y * width + x] = white;
        }

        Vector2 starCenter = new Vector2(164f, 80f);
        Vector2[] points = new Vector2[10];
        for (int i = 0; i < points.Length; i++)
        {
            float angle = Mathf.PI * .5f + i * Mathf.PI / 5f;
            float radius = (i % 2 == 0) ? 22f : 9.5f;
            points[i] = starCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
        }
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            if (PointInPolygon(new Vector2(x + .5f, y + .5f), points))
                pixels[y * width + x] = white;
        }
        texture.SetPixels(pixels);
        texture.Apply(false, true);
        return texture;
    }

    static bool PointInPolygon(Vector2 point, Vector2[] polygon)
    {
        bool inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            bool crosses = ((polygon[i].y > point.y) != (polygon[j].y > point.y)) &&
                (point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y) /
                ((polygon[j].y - polygon[i].y) + .0001f) + polygon[i].x);
            if (crosses) inside = !inside;
        }
        return inside;
    }

    void BuildInventoryUi()
    {
        Transform canvas = transform;
        inventoryButton = MakeButton(canvas, "ÇANTA", new Vector2(1f, 1f),
            new Vector2(-105f, -58f), new Vector2(150f, 62f), new Color(.11f, .15f, .2f, .94f),
            TogglePanel);

        panel = new GameObject("Inventory panel", typeof(Image));
        panel.transform.SetParent(canvas, false);
        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = panelRect.anchorMax = new Vector2(1f, 1f);
        panelRect.pivot = new Vector2(1f, 1f);
        panelRect.anchoredPosition = new Vector2(-22f, -132f);
        panelRect.sizeDelta = new Vector2(310f, 250f);
        panel.GetComponent<Image>().color = new Color(.035f, .045f, .06f, .97f);

        Text title = MakeText(panel.transform, "ENVANTER", new Vector2(0f, 1f),
            new Vector2(0f, -30f), new Vector2(280f, 42f), 25, FontStyle.Bold, Color.white);
        title.alignment = TextAnchor.MiddleCenter;

        Text item = MakeText(panel.transform, "TESBİH  •  33 TANELİ", new Vector2(0f, 1f),
            new Vector2(0f, -86f), new Vector2(280f, 38f), 20, FontStyle.Bold,
            new Color(.95f, .82f, .56f));
        item.alignment = TextAnchor.MiddleCenter;

        statusText = MakeText(panel.transform, "Ahşap taneli tesbih", new Vector2(0f, 1f),
            new Vector2(0f, -119f), new Vector2(280f, 30f), 15, FontStyle.Normal,
            new Color(.83f, .86f, .9f));
        statusText.alignment = TextAnchor.MiddleCenter;

        takeButton = MakeButton(panel.transform, "ELİNE AL", new Vector2(.5f, 1f),
            new Vector2(-76f, -183f), new Vector2(132f, 54f), new Color(.13f, .42f, .29f, 1f),
            ToggleHeld);
        // Keep the shake control on the HUD, not inside the inventory panel:
        // it must appear immediately whenever the tasbih is held.
        shakeButton = MakeButton(canvas, "SALLA", new Vector2(1f, 0f),
            new Vector2(-105f, 145f), new Vector2(150f, 62f), new Color(.54f, .31f, .13f, 1f),
            ToggleShake);
        shakeButton.gameObject.SetActive(false);
        panel.SetActive(false);
    }

    Button MakeButton(Transform parent, string label, Vector2 anchor, Vector2 position,
        Vector2 size, Color color, UnityEngine.Events.UnityAction action)
    {
        GameObject buttonObject = new GameObject(label + " button", typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Image image = buttonObject.GetComponent<Image>();
        image.color = color;
        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);
        Text text = MakeText(buttonObject.transform, label, new Vector2(.5f, .5f),
            Vector2.zero, size, 18, FontStyle.Bold, Color.white);
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return button;
    }

    Text MakeText(Transform parent, string value, Vector2 anchor, Vector2 position,
        Vector2 size, int fontSize, FontStyle style, Color color)
    {
        GameObject textObject = new GameObject(value + " text", typeof(Text));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = anchor;
        rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        Text text = textObject.GetComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        return text;
    }

    void TogglePanel()
    {
        if (panel != null) panel.SetActive(!panel.activeSelf);
    }

    void ToggleHeld()
    {
        SetHeld(!isHeld);
    }

    void SetHeld(bool held)
    {
        isHeld = held;
        isShaking = false;
        if (tasbihRoot != null) tasbihRoot.gameObject.SetActive(held);
        if (takeButton != null)
        {
            Text label = takeButton.GetComponentInChildren<Text>();
            if (label != null) label.text = held ? "YERİNE KOY" : "ELİNE AL";
        }
        if (shakeButton != null)
        {
            shakeButton.gameObject.SetActive(held);
            shakeButton.interactable = held;
            Text shakeLabel = shakeButton.GetComponentInChildren<Text>();
            if (shakeLabel != null) shakeLabel.text = "SALLA";
        }
        if (statusText != null) statusText.text = held ? "Tesbih elinde" : "Envanterde duruyor";
    }

    void ToggleShake()
    {
        if (!isHeld) return;
        isShaking = !isShaking;
        shakeClock = 0f;
        if (statusText != null) statusText.text = isShaking ? "Tesbih sallanıyor" : "Tesbih elinde";
        Text label = shakeButton != null ? shakeButton.GetComponentInChildren<Text>() : null;
        if (label != null) label.text = isShaking ? "DURDUR" : "SALLA";
    }

    void LateUpdate()
    {
        if (!isHeld || rightHand == null || tasbihRoot == null) return;
        if (isShaking)
        {
            shakeClock += Time.deltaTime;
            float wave = Mathf.Sin(shakeClock * 13f);
            float fast = Mathf.Sin(shakeClock * 21f + .7f);
            Quaternion offset = Quaternion.Euler(12f + wave * 16f, fast * 11f, wave * 20f);
            tasbihRoot.localRotation = baseTasbihRotation * offset;
            tasbihRoot.localPosition = new Vector3(.025f + fast * .012f, -.025f + wave * .014f, .045f);
            swingPivot.localRotation = Quaternion.Euler(wave * 25f, fast * 17f, wave * 30f);
        }
        else
        {
            tasbihRoot.localRotation = Quaternion.Slerp(tasbihRoot.localRotation,
                baseTasbihRotation, Time.deltaTime * 8f);
            tasbihRoot.localPosition = Vector3.Lerp(tasbihRoot.localPosition,
                new Vector3(.025f, -.025f, .045f), Time.deltaTime * 8f);
            swingPivot.localRotation = Quaternion.Slerp(swingPivot.localRotation,
                Quaternion.identity, Time.deltaTime * 8f);
        }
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
}
