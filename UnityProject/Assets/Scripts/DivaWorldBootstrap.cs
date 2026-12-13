using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class DivaWorldBootstrap : MonoBehaviour
{
    private Transform player;
    private CharacterController controller;
    private Camera gameCamera;
    private TouchStick stick;
    private string startupError;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateRuntime()
    {
        if (FindObjectOfType<DivaWorldBootstrap>() == null)
            new GameObject("Diva Simulator Runtime").AddComponent<DivaWorldBootstrap>();
    }

    private void Start()
    {
        try
        {
            Application.targetFrameRate = 60;
            Application.runInBackground = true;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            BuildNeighborhood();
            BuildPlayer();
            BuildCamera();
            BuildTouchUI();
        }
        catch (Exception ex)
        {
            startupError = "Diva Simulator baslatilamadi: " + ex.GetType().Name + "\\n" + ex.Message;
            Debug.LogError(startupError + "\\n" + ex.StackTrace);
        }
    }

    private void OnGUI()
    {
        if (string.IsNullOrEmpty(startupError)) return;
        GUI.color = new Color(0.08f, 0.08f, 0.1f, 0.96f);
        GUI.Box(new Rect(12, 12, Screen.width - 24, Screen.height - 24), "");
        GUI.color = Color.white;
        GUI.Label(new Rect(28, 28, Screen.width - 56, Screen.height - 56), startupError);
    }

    private Material Mat(Color color, float metallic = 0f)
    {
        Shader shader = Shader.Find("Standard");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Unlit/Color");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) throw new System.InvalidOperationException("Uygun goruntu shader'i bulunamadi.");
        Material m = new Material(shader);
        m.color = color;
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.22f);
        return m;
    }

    private GameObject Cube(string name, Vector3 pos, Vector3 scale, Material mat, Transform parent = null)
    {
        GameObject o = GameObject.CreatePrimitive(PrimitiveType.Cube);
        o.name = name;
        o.transform.SetParent(parent, false);
        o.transform.position = pos;
        o.transform.localScale = scale;
        o.GetComponent<Renderer>().material = mat;
        return o;
    }

    private void BuildNeighborhood()
    {
        Material grass = Mat(new Color(0.31f, 0.48f, 0.29f));
        Material asphalt = Mat(new Color(0.19f, 0.20f, 0.22f));
        Material sidewalk = Mat(new Color(0.67f, 0.65f, 0.59f));
        Material[] walls = {
            Mat(new Color(0.84f, 0.70f, 0.55f)),
            Mat(new Color(0.79f, 0.78f, 0.68f)),
            Mat(new Color(0.72f, 0.78f, 0.82f)),
            Mat(new Color(0.88f, 0.77f, 0.72f))
        };
        Material[] roofs = {
            Mat(new Color(0.34f, 0.16f, 0.14f)),
            Mat(new Color(0.27f, 0.29f, 0.32f)),
            Mat(new Color(0.55f, 0.28f, 0.18f))
        };
        Material window = Mat(new Color(0.20f, 0.39f, 0.48f), 0.15f);
        Material door = Mat(new Color(0.28f, 0.17f, 0.12f));
        Material trunk = Mat(new Color(0.30f, 0.19f, 0.12f));
        Material leaves = Mat(new Color(0.18f, 0.38f, 0.20f));

        Cube("Grass ground", new Vector3(0, -0.18f, 0), new Vector3(90, 0.3f, 90), grass);
        Cube("Neighborhood road", new Vector3(0, -0.015f, 0), new Vector3(9, 0.12f, 75), asphalt);
        Cube("Left sidewalk", new Vector3(-5.4f, 0.02f, 0), new Vector3(1.7f, 0.18f, 75), sidewalk);
        Cube("Right sidewalk", new Vector3(5.4f, 0.02f, 0), new Vector3(1.7f, 0.18f, 75), sidewalk);

        for (int i = 0; i < 8; i++)
        {
            float z = -29f + i * 8.2f;
            BuildHouse(new Vector3(-12f, 0, z), walls[i % walls.Length], roofs[i % roofs.Length], window, door);
            BuildHouse(new Vector3(12f, 0, z + 3f), walls[(i + 2) % walls.Length], roofs[(i + 1) % roofs.Length], window, door);
            if (i % 2 == 0)
            {
                BuildTree(new Vector3(-7.2f, 0, z + 3f), trunk, leaves);
                BuildTree(new Vector3(7.2f, 0, z - 1f), trunk, leaves);
            }
        }

        RenderSettings.ambientLight = new Color(0.63f, 0.65f, 0.70f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.69f, 0.75f, 0.80f);
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 35f;
        RenderSettings.fogEndDistance = 85f;

        GameObject sun = new GameObject("Warm afternoon sun");
        Light light = sun.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.15f;
        sun.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
    }

    private void BuildHouse(Vector3 p, Material wall, Material roof, Material glass, Material door)
    {
        Cube("House facade", p + new Vector3(0, 1.8f, 0), new Vector3(6.2f, 3.6f, 5.2f), wall);
        Cube("Front door", p + new Vector3(0, 1.05f, -2.63f), new Vector3(1.15f, 2.1f, 0.12f), door);
        Cube("Window left", p + new Vector3(-1.85f, 2.0f, -2.66f), new Vector3(1.25f, 1.1f, 0.12f), glass);
        Cube("Window right", p + new Vector3(1.85f, 2.0f, -2.66f), new Vector3(1.25f, 1.1f, 0.12f), glass);
        Cube("Roof left slope", p + new Vector3(-1.55f, 4.0f, 0), new Vector3(3.65f, 0.28f, 6.0f), roof).transform.rotation = Quaternion.Euler(0, 0, -27f);
        Cube("Roof right slope", p + new Vector3(1.55f, 4.0f, 0), new Vector3(3.65f, 0.28f, 6.0f), roof).transform.rotation = Quaternion.Euler(0, 0, 27f);
    }

    private void BuildTree(Vector3 p, Material trunk, Material leaves)
    {
        GameObject t = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        t.name = "Tree trunk";
        t.transform.position = p + Vector3.up;
        t.transform.localScale = new Vector3(0.28f, 1f, 0.28f);
        t.GetComponent<Renderer>().material = trunk;
        GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crown.name = "Tree crown";
        crown.transform.position = p + Vector3.up * 2.6f;
        crown.transform.localScale = new Vector3(2.0f, 2.1f, 2.0f);
        crown.GetComponent<Renderer>().material = leaves;
    }

    private void BuildPlayer()
    {
        GameObject root = new GameObject("Diva Player");
        root.transform.position = new Vector3(0, 0.2f, -7f);
        player = root.transform;
        controller = root.AddComponent<CharacterController>();
        controller.height = 1.85f;
        controller.radius = 0.38f;
        controller.center = new Vector3(0, 0.92f, 0);
        controller.stepOffset = 0.3f;

        Material outfit = Mat(new Color(0.78f, 0.16f, 0.42f));
        Material skin = Mat(new Color(0.83f, 0.61f, 0.48f));
        Material hair = Mat(new Color(0.12f, 0.075f, 0.06f));
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Diva outfit";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0, 0.91f, 0);
        body.transform.localScale = new Vector3(0.72f, 0.66f, 0.48f);
        Destroy(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().material = outfit;

        GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        head.name = "Head";
        head.transform.SetParent(root.transform, false);
        head.transform.localPosition = new Vector3(0, 1.72f, 0);
        head.transform.localScale = new Vector3(0.48f, 0.53f, 0.46f);
        Destroy(head.GetComponent<Collider>());
        head.GetComponent<Renderer>().material = skin;

        GameObject hairCap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        hairCap.name = "Hair";
        hairCap.transform.SetParent(root.transform, false);
        hairCap.transform.localPosition = new Vector3(0, 1.94f, 0.015f);
        hairCap.transform.localScale = new Vector3(0.53f, 0.43f, 0.52f);
        Destroy(hairCap.GetComponent<Collider>());
        hairCap.GetComponent<Renderer>().material = hair;
    }

    private void BuildCamera()
    {
        GameObject cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        gameCamera = cam.AddComponent<Camera>();
        gameCamera.enabled = true;
        gameCamera.clearFlags = CameraClearFlags.SolidColor;
        gameCamera.backgroundColor = new Color(0.58f, 0.76f, 0.88f);
        gameCamera.nearClipPlane = 0.1f;
        gameCamera.farClipPlane = 150f;
        gameCamera.fieldOfView = 62f;
        cam.transform.position = player.position + new Vector3(0, 5.2f, -7.5f);
        cam.transform.LookAt(player.position + Vector3.up * 1.1f);
        cam.AddComponent<AudioListener>();
        CameraFollow follow = cam.AddComponent<CameraFollow>();
        follow.target = player;
    }

    private void BuildTouchUI()
    {
        if (FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        GameObject canvasObject = new GameObject("Mobile UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject baseObject = new GameObject("Touch joystick", typeof(Image));
        baseObject.transform.SetParent(canvasObject.transform, false);
        RectTransform baseRect = baseObject.GetComponent<RectTransform>();
        baseRect.anchorMin = new Vector2(0, 0);
        baseRect.anchorMax = new Vector2(0, 0);
        baseRect.pivot = new Vector2(0, 0);
        baseRect.anchoredPosition = new Vector2(55, 55);
        baseRect.sizeDelta = new Vector2(170, 170);
        Image baseImage = baseObject.GetComponent<Image>();
        baseImage.color = new Color(0.08f, 0.08f, 0.1f, 0.35f);

        GameObject handleObject = new GameObject("Joystick handle", typeof(Image));
        handleObject.transform.SetParent(baseObject.transform, false);
        RectTransform handleRect = handleObject.GetComponent<RectTransform>();
        handleRect.anchorMin = new Vector2(0.5f, 0.5f);
        handleRect.anchorMax = new Vector2(0.5f, 0.5f);
        handleRect.pivot = new Vector2(0.5f, 0.5f);
        handleRect.sizeDelta = new Vector2(72, 72);
        Image handleImage = handleObject.GetComponent<Image>();
        handleImage.color = new Color(1f, 0.82f, 0.91f, 0.85f);
        stick = baseObject.AddComponent<TouchStick>();
        stick.handle = handleRect;
    }

    private void Update()
    {
        if (controller == null || stick == null) return;
        Vector2 input = stick.Value;
        Vector3 forward = gameCamera.transform.forward;
        forward.y = 0;
        forward.Normalize();
        Vector3 right = gameCamera.transform.right;
        right.y = 0;
        right.Normalize();
        Vector3 move = (right * input.x + forward * input.y);
        if (move.sqrMagnitude > 1f) move.Normalize();
        if (move.sqrMagnitude > 0.001f)
            player.rotation = Quaternion.Slerp(player.rotation, Quaternion.LookRotation(move), Time.deltaTime * 12f);
        Vector3 velocity = move * 4.2f + Vector3.down * 9.81f;
        controller.Move(velocity * Time.deltaTime);
    }
}

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    private void LateUpdate()
    {
        if (target == null) return;
        Vector3 desired = target.position + new Vector3(0, 5.2f, -7.5f);
        transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * 5f);
        transform.LookAt(target.position + Vector3.up * 1.05f);
    }
}

public class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform handle;
    public Vector2 Value { get; private set; }
    private RectTransform rect;

    private void Awake() { rect = GetComponent<RectTransform>(); }
    public void OnPointerDown(PointerEventData eventData) { OnDrag(eventData); }
    public void OnDrag(PointerEventData eventData)
    {
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out local)) return;
        Vector2 half = rect.sizeDelta * 0.5f;
        Vector2 v = new Vector2(local.x / half.x, local.y / half.y);
        Value = Vector2.ClampMagnitude(v, 1f);
        handle.anchoredPosition = Value * 48f;
    }
    public void OnPointerUp(PointerEventData eventData)
    {
        Value = Vector2.zero;
        handle.anchoredPosition = Vector2.zero;
    }
}
