using UnityEngine;

public sealed class StarterMobileHud : MonoBehaviour
{
    ThirdPersonController player;
    Texture2D circle;
    int moveFinger = -1;
    Vector2 joystickCenter;
    Vector2 joystickKnob;
    Vector2 moveInput;
    bool joystickActive;
    GUIStyle jumpStyle;
    bool loggedHud;
    bool gameStarted;

    public void SetPlayer(ThirdPersonController value) => player = value;
    public void SetGameStarted(bool value)
    {
        gameStarted = value;
        if (!value)
        {
            moveInput = Vector2.zero;
            joystickActive = false;
            joystickKnob = joystickCenter;
            if (player != null) player.SetMobileMove(Vector2.zero);
        }
        Debug.Log("Bickin HUD state: gameStarted=" + gameStarted + "; player=" + (player != null));
    }

    void Awake()
    {
        circle = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++)
        for (int x = 0; x < 64; x++)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
            circle.SetPixel(x, y, d <= 30f ? Color.white : Color.clear);
        }
        circle.Apply();
        joystickCenter = new Vector2(Screen.width * 0.16f, Screen.height * 0.78f);
        joystickKnob = joystickCenter;
    }

    void Update()
    {
        if (player == null || !gameStarted) { moveInput = Vector2.zero; if (player != null) player.SetMobileMove(Vector2.zero); return; }
        if (Application.isMobilePlatform) ReadTouches();
        else
        {
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            moveInput = Vector2.ClampMagnitude(moveInput, 1f);
            joystickActive = moveInput.sqrMagnitude > 0.01f;
            joystickKnob = joystickCenter + moveInput * (Mathf.Min(Screen.width, Screen.height) * 0.105f);
            if (Input.GetKeyDown(KeyCode.Space)) player.QueueJump();
        }
        player.SetMobileMove(moveInput);
    }

    void ReadTouches()
    {
        float min = Mathf.Min(Screen.width, Screen.height);
        float radius = min * 0.115f;
        joystickCenter = new Vector2(Screen.width * 0.16f, Screen.height * 0.78f);
        bool moveFound = false;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Began && touch.position.x < Screen.width * 0.46f && moveFinger == -1)
            {
                moveFinger = touch.fingerId;
                joystickActive = true;
            }

            if (touch.fingerId == moveFinger)
            {
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    moveFinger = -1;
                    moveInput = Vector2.zero;
                    joystickKnob = joystickCenter;
                    joystickActive = false;
                }
                else
                {
                    Vector2 guiTouchPosition = new Vector2(touch.position.x, Screen.height - touch.position.y);
                    Vector2 delta = guiTouchPosition - joystickCenter;
                    // GUI Y ekseni yukarıdan aşağıya, dokunmatik Y ekseni aşağıdan yukarıya artar.
                    // Görsel top parmağı izler; karakter girdisinde yukarı yön pozitif kalır.
                    Vector2 fingerDelta = Vector2.ClampMagnitude(delta, radius);
                    joystickKnob = joystickCenter + fingerDelta;
                    moveInput = new Vector2(fingerDelta.x, -fingerDelta.y) / radius;
                    moveFound = true;
                }
            }

            // Separate right-side finger can jump while the left finger moves.
            if (touch.phase == TouchPhase.Began &&
                touch.position.x > Screen.width * 0.72f &&
                touch.position.y < Screen.height * 0.58f)
                player.QueueJump();
        }

        if (!moveFound && moveFinger == -1) moveInput = Vector2.zero;
    }

    void OnGUI()
    {
        if (player == null || !gameStarted) return;
        if (!loggedHud)
        {
            loggedHud = true;
            Debug.Log("Bickin HUD: OnGUI çizildi; joystick ve zıplama alanı hazır. Mobile=" + Application.isMobilePlatform);
        }

        float min = Mathf.Min(Screen.width, Screen.height);
        float radius = min * 0.115f;
        if (circle == null) return;

        // Circular base and a finger-following circular thumb.
        Color old = GUI.color;
        GUI.color = new Color(0.06f, 0.08f, 0.10f, 0.48f);
        GUI.DrawTexture(new Rect(joystickCenter.x - radius, joystickCenter.y - radius, radius * 2, radius * 2), circle);
        GUI.color = new Color(0.95f, 0.78f, 0.28f, 0.88f);
        float knob = radius * 0.86f;
        GUI.DrawTexture(new Rect(joystickKnob.x - knob * 0.5f, joystickKnob.y - knob * 0.5f, knob, knob), circle);

        float jump = min * 0.145f;
        Rect jumpRect = new Rect(Screen.width - jump * 1.55f, Screen.height - jump * 1.55f, jump, jump);
        if (jumpStyle == null)
        {
            jumpStyle = new GUIStyle(GUI.skin.button);
            jumpStyle.alignment = TextAnchor.MiddleCenter;
            jumpStyle.fontStyle = FontStyle.Bold;
            jumpStyle.fontSize = Mathf.Max(18, (int)(jump * 0.23f));
            jumpStyle.normal.background = circle;
            jumpStyle.hover.background = circle;
            jumpStyle.active.background = circle;
            jumpStyle.normal.textColor = Color.white;
            jumpStyle.hover.textColor = Color.yellow;
            jumpStyle.active.textColor = Color.white;
        }
        GUI.color = new Color(0.78f, 0.25f, 0.12f, 0.92f);
        if (GUI.Button(jumpRect, "ZIPLA", jumpStyle)) player.QueueJump();
        GUI.color = old;
    }

    void OnDestroy()
    {
        if (circle != null) Destroy(circle);
    }
}
