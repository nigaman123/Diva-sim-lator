using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public sealed class ThirdPersonController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] float moveSpeed = 4.8f;
    [SerializeField] float rotationSpeed = 13f;
    [SerializeField] float jumpHeight = 1.35f;
    [SerializeField] float gravity = -22f;
    [SerializeField] Transform cameraTransform;
    [SerializeField] Transform visualRoot;

    CharacterController controller;
    Vector3 verticalVelocity;
    Vector2 mobileMove;
    bool jumpQueued;
    int moveFinger = -1;
    Vector2 moveTouchOrigin;
    Animation characterAnimation;
    BickinOyun bickinOyun;
    bool jumpAnimationActive;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (visualRoot == null && transform.childCount > 0) visualRoot = transform.GetChild(0);
        if (visualRoot != null) characterAnimation = visualRoot.GetComponent<Animation>();
        bickinOyun = GetComponent<BickinOyun>();
    }

    public void SetVisualRoot(GameObject model)
    {
        visualRoot = model != null ? model.transform : null;
        characterAnimation = visualRoot != null ? visualRoot.GetComponent<Animation>() : null;
    }

    public void SetCamera(Transform value) => cameraTransform = value;
    public void SetMobileMove(Vector2 value) => mobileMove = Vector2.ClampMagnitude(value, 1f);
    public void QueueJump() => jumpQueued = true;

    void Update()
    {
        Vector2 input = mobileMove;
        if (Application.isMobilePlatform)
        {
            input = ReadMobileMove();
        }
        else
        {
            input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            input = Vector2.ClampMagnitude(input, 1f);
        }

        Vector3 forward = cameraTransform != null ? cameraTransform.forward : Vector3.forward;
        Vector3 right = cameraTransform != null ? cameraTransform.right : Vector3.right;
        forward.y = 0f; right.y = 0f;
        forward.Normalize(); right.Normalize();
        Vector3 move = forward * input.y + right * input.x;

        if (move.sqrMagnitude > 0.001f)
        {
            Quaternion target = Quaternion.LookRotation(move, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationSpeed * Time.deltaTime);
        }

        if (controller.isGrounded && verticalVelocity.y < 0f) verticalVelocity.y = -2f;
        bool pressedJump = jumpQueued || (!Application.isMobilePlatform && Input.GetButtonDown("Jump"));
        jumpQueued = false;
        if (pressedJump && controller.isGrounded)
        {
            verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            if (characterAnimation != null && characterAnimation["jump"] != null)
            {
                characterAnimation.CrossFade("jump", 0.08f);
                jumpAnimationActive = true;
            }
            if (bickinOyun == null) bickinOyun = GetComponent<BickinOyun>();
            if (bickinOyun != null) bickinOyun.ZiplamaAnimasyonu();
        }

        verticalVelocity.y += gravity * Time.deltaTime;
        controller.Move((move * moveSpeed + verticalVelocity) * Time.deltaTime);
        if (jumpAnimationActive && (controller.isGrounded || verticalVelocity.y <= 0f)) jumpAnimationActive = false;
        if (!jumpAnimationActive) UpdateAnimation(input.magnitude);
    }

    Vector2 ReadMobileMove()
    {
        Vector2 value = Vector2.zero;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.phase == TouchPhase.Began && t.position.x < Screen.width * 0.48f)
            {
                moveFinger = t.fingerId;
                moveTouchOrigin = t.position;
            }
            if (t.fingerId != moveFinger) continue;
            if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                value = Vector2.ClampMagnitude((t.position - moveTouchOrigin) / 75f, 1f);
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                moveFinger = -1;
        }
        return value;
    }

    void UpdateAnimation(float amount)
    {
        if (characterAnimation == null || jumpAnimationActive) return;
        string state = amount > 0.65f ? "run" : amount > 0.08f ? "walk" : "idle";
        if (characterAnimation[state] != null && !characterAnimation.IsPlaying(state))
            characterAnimation.CrossFade(state, 0.15f);
    }
}
