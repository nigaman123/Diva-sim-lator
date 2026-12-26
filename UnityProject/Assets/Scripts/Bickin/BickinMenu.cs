using UnityEngine;

[DefaultExecutionOrder(2000)]
public class BickinMenu : MonoBehaviour
{
    static bool gosterildi;
    Transform oyuncu;
    BickinOyun oyun;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Baslat()
    {
        gosterildi = false;
        if (FindFirstObjectByType<BickinMenu>() == null)
            DontDestroyOnLoad(new GameObject("BickinMenu", typeof(BickinMenu)));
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
        }
        if (!oyun)
        {
            oyun = FindFirstObjectByType<BickinOyun>();
            if (oyun) oyun.enabled = false;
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
        k.transform.position = oyuncu.position + new Vector3(-35f, 30f, -35f);
        k.transform.LookAt(oyuncu.position + Vector3.up * 3f);
    }

    void OnGUI()
    {
        if (gosterildi || !oyuncu) return;
        float b = Screen.height * 0.11f;
        var baslik = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = (int)(b * 1.2f),
            fontStyle = FontStyle.Bold,
            richText = true
        };
        var r = new Rect(0, b * 0.4f, Screen.width, b * 2f);
        baslik.normal.textColor = Color.black;
        GUI.Label(new Rect(r.x + 5, r.y + 5, r.width, r.height), "BIÇKIN SİMÜLATÖR", baslik);
        baslik.normal.textColor = Color.white;
        GUI.Label(r, "<color=#FFC300>B</color>IÇKIN <color=#FF5533>S</color>İMÜLATÖR", baslik);

        GUI.skin.button.fontSize = (int)(b * 0.45f);
        float x = b * 0.6f;
        if (GUI.Button(new Rect(x, b * 3.5f, b * 4f, b), "OYNA"))
        {
            gosterildi = true;
            Time.timeScale = 1f;
            if (oyun) oyun.enabled = true;
        }
        if (GUI.Button(new Rect(x, b * 4.8f, b * 4f, b), "ÇIKIŞ")) Application.Quit();
    }
}
