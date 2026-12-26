using UnityEngine;

[DefaultExecutionOrder(2000)]
public class BickinMenu : MonoBehaviour
{
    static bool gosterildi;
    public static bool GameStarted => gosterildi;
    Transform oyuncu;
    BickinOyun oyun;
    Texture2D panelTexture;
    Texture2D buttonTexture;
    GUIStyle buttonStyle;
    GUIStyle titleStyle;
    bool hudLogged;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Baslat()
    {
        gosterildi = false;
        if (FindFirstObjectByType<BickinMenu>() == null)
            DontDestroyOnLoad(new GameObject("BickinMenu", typeof(BickinMenu)));
    }

    void Start()
    {
        LoadMenuPack();
    }

    void LoadMenuPack()
    {
        Sprite[] sprites = Resources.LoadAll<Sprite>("KenneyUI");
        foreach (Sprite sprite in sprites)
        {
            string n = sprite.name.ToLowerInvariant();
            if (buttonTexture == null && (n.Contains("button") || n.Contains("btn")))
                buttonTexture = sprite.texture;
            if (panelTexture == null && (n.Contains("panel") || n.Contains("window") || n.Contains("box")))
                panelTexture = sprite.texture;
        }
        if (buttonTexture == null || panelTexture == null)
        {
            Texture2D[] textures = Resources.LoadAll<Texture2D>("KenneyUI");
            foreach (Texture2D texture in textures)
            {
                string n = texture.name.ToLowerInvariant();
                if (buttonTexture == null && (n.Contains("button") || n.Contains("btn"))) buttonTexture = texture;
                if (panelTexture == null && (n.Contains("panel") || n.Contains("window") || n.Contains("box"))) panelTexture = texture;
            }
        }
        if (sprites.Length > 0 || buttonTexture != null || panelTexture != null)
            Debug.Log("Bickin menu: Kenney UI paketi kullanıldı; sprite=" + sprites.Length + ", buttonTexture=" + (buttonTexture != null) + ", panelTexture=" + (panelTexture != null));
        else
            Debug.LogError("Bickin menu: Kenney UI paketi Resources/KenneyUI içinde bulunamadı.");
    }

    void Update()
    {
        if (gosterildi) return;
        if (!oyuncu)
        {
            var p = GameObject.FindWithTag("Player");
            if (!p) p = GameObject.Find("Player");
            if (!p) p = GameObject.Find("Player(Clone)");
            if (!p) return;
            oyuncu = p.transform;
            Golgeler();
            Debug.Log("Bickin menu: Player bulundu.");
        }
        if (!oyun)
        {
            oyun = oyuncu.GetComponent<BickinOyun>();
            if (oyun)
            {
                oyun.enabled = false;
                Debug.Log("Bickin menu: BickinOyun menü sırasında kapalı; OYNA ile yeniden açılacak.");
            }
        }
        Time.timeScale = 0f;
    }

    static void Golgeler()
    {
        bool gunesVar = false;
        foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type != LightType.Directional) continue;
            gunesVar = true;
            l.shadows = LightShadows.Soft;
            l.shadowStrength = 0.8f;
        }
        if (!gunesVar)
        {
            var g = new GameObject("Gunes").AddComponent<Light>();
            g.type = LightType.Directional;
            g.shadows = LightShadows.Soft;
            g.transform.rotation = Quaternion.Euler(45f, -35f, 0f);
        }
        QualitySettings.shadowDistance = 80f;
    }

    void LateUpdate()
    {
        var k = Camera.main;
        if (gosterildi || !oyuncu || !k) return;
        // Elevated diagonal city overview for the title screen.
        k.transform.position = oyuncu.position + new Vector3(-24f, 19f, -24f);
        k.transform.LookAt(oyuncu.position + Vector3.up * 2f);
    }

    void OnGUI()
    {
        if (gosterildi || !oyuncu) return;
        float scale = Mathf.Min(Screen.width, Screen.height);
        float panelW = Screen.width * 0.34f;
        Rect panel = new Rect(Screen.width * 0.025f, Screen.height * 0.08f, panelW, Screen.height * 0.84f);
        Color previous = GUI.color;
        if (panelTexture != null)
        {
            GUI.color = new Color(0.12f, 0.15f, 0.19f, 0.9f);
            GUI.DrawTexture(panel, panelTexture, ScaleMode.StretchToFill, true);
        }
        else
        {
            GUI.color = new Color(0.025f, 0.045f, 0.065f, 0.86f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
        }

        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label);
            titleStyle.alignment = TextAnchor.MiddleCenter;
            titleStyle.fontSize = Mathf.RoundToInt(scale * 0.075f);
            titleStyle.fontStyle = FontStyle.Bold;
            titleStyle.wordWrap = true;
        }
        titleStyle.normal.textColor = new Color(0.05f, 0.03f, 0.02f, 0.9f);
        GUI.Label(new Rect(panel.x + 5, panel.y + panel.height * 0.09f + 5, panel.width - 10, panel.height * 0.23f), "BIÇKIN\nSİMÜLATÖR", titleStyle);
        titleStyle.normal.textColor = new Color(1f, 0.72f, 0.18f);
        GUI.Label(new Rect(panel.x, panel.y + panel.height * 0.09f, panel.width - 10, panel.height * 0.23f), "BIÇKIN\nSİMÜLATÖR", titleStyle);

        if (buttonStyle == null)
        {
            buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.alignment = TextAnchor.MiddleCenter;
            buttonStyle.fontSize = Mathf.RoundToInt(scale * 0.035f);
            buttonStyle.fontStyle = FontStyle.Bold;
            buttonStyle.normal.textColor = Color.white;
            buttonStyle.hover.textColor = Color.yellow;
            if (buttonTexture != null)
            {
                buttonStyle.normal.background = buttonTexture;
                buttonStyle.hover.background = buttonTexture;
                buttonStyle.active.background = buttonTexture;
            }
        }
        float bw = panel.width * 0.78f;
        float bh = scale * 0.105f;
        float bx = panel.x + (panel.width - bw) * 0.5f;
        float by = panel.y + panel.height * 0.47f;
        if (GUI.Button(new Rect(bx, by, bw, bh), "OYNA", buttonStyle))
        {
            gosterildi = true;
            Time.timeScale = 1f;
            if (!oyuncu)
            {
                var p = GameObject.FindWithTag("Player");
                if (!p) p = GameObject.Find("Player");
                if (p) oyuncu = p.transform;
            }
            if (!oyun && oyuncu) oyun = oyuncu.GetComponent<BickinOyun>();
            if (oyun) oyun.enabled = true;
            var controller = oyuncu ? oyuncu.GetComponent<ThirdPersonController>() : null;
            if (controller) controller.enabled = true;
            var hud = FindFirstObjectByType<StarterMobileHud>();
            if (hud) hud.SetGameStarted(true);
            var followCamera = FindFirstObjectByType<OrbitFollowCamera>();
            if (followCamera) followCamera.SnapToTarget();
            Debug.Log("Bickin menu: OYNA; timeScale=" + Time.timeScale +
                "; controller=" + (controller != null && controller.enabled) +
                "; HUD=" + (hud != null) + "; cameraSnap=" + (followCamera != null));
        }
        if (GUI.Button(new Rect(bx, by + bh * 1.28f, bw, bh), "ÇIKIŞ", buttonStyle))
            Application.Quit();

        GUI.color = new Color(1f, 1f, 1f, 0.75f);
        GUI.Label(new Rect(panel.x + 12, panel.yMax - scale * 0.07f, panel.width - 24, scale * 0.04f),
            "MAHALLE SENİ BEKLİYOR", GUI.skin.label);
        GUI.color = previous;
    }
}
