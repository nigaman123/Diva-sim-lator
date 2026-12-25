using UnityEngine;

public sealed class StarterMobileHud : MonoBehaviour
{
    ThirdPersonController player;
    GUIStyle buttonStyle;
    public void SetPlayer(ThirdPersonController value) => player = value;

    void OnGUI()
    {
        if (!Application.isMobilePlatform || player == null) return;
        if (buttonStyle == null)
        {
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Max(18, Screen.height / 32), fontStyle = FontStyle.Bold };
        }
        float size = Mathf.Min(Screen.width, Screen.height) * 0.16f;
        Rect jump = new Rect(Screen.width - size * 1.35f, Screen.height - size * 1.45f, size, size);
        if (GUI.Button(jump, "ZIPLA", buttonStyle)) player.QueueJump();
        Rect hint = new Rect(18, 14, Screen.width - size * 2.1f, 34);
        GUI.Label(hint, "Sol taraf: hareket   •   Sağ taraf: kamerayı döndür");
    }
}
