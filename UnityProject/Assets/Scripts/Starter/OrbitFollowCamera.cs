using UnityEngine;

public sealed class OrbitFollowCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float distance = 4.6f;
    [SerializeField] float height = 1.65f;
    [SerializeField] float sensitivity = 0.18f;
    [SerializeField] float smooth = 10f;
    [SerializeField] float returnDelay = 6f;
    [SerializeField] float defaultPitch = 10f;

    float yawOffset;
    float pitchOffset;
    float lastLookTime;
    int activeTouch = -1;
    Vector2 lastMousePosition;

    public void SetTarget(Transform value) => target = value;

    void LateUpdate()
    {
        if (target == null) return;

        ReadLookInput();

        // After the player stops adjusting the camera, smoothly return to
        // the normal over-the-shoulder view behind the character.
        if (Time.unscaledTime - lastLookTime >= returnDelay)
        {
            yawOffset = Mathf.LerpAngle(yawOffset, 0f, smooth * Time.deltaTime);
            pitchOffset = Mathf.Lerp(pitchOffset, 0f, smooth * Time.deltaTime);
        }

        float yaw = target.eulerAngles.y + yawOffset;
        float pitch = Mathf.Clamp(defaultPitch + pitchOffset, -8f, 62f);
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + Vector3.up * height;
        Vector3 desired = focus - rotation * Vector3.forward * distance;

        // Smooth movement only: no camera bob or walking shake.
        transform.position = Vector3.Lerp(transform.position, desired, smooth * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(focus - transform.position),
            smooth * Time.deltaTime
        );
    }

    void ReadLookInput()
    {
        if (!Application.isMobilePlatform)
        {
            if (Input.GetMouseButtonDown(0))
                lastMousePosition = Input.mousePosition;

            if (Input.GetMouseButton(0))
            {
                Vector2 position = Input.mousePosition;
                if (lastMousePosition.x >= Screen.width * 0.48f)
                    ApplyLook(position - lastMousePosition);
                lastMousePosition = position;
            }
            return;
        }

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);

            if (touch.phase == TouchPhase.Began &&
                touch.position.x >= Screen.width * 0.48f)
            {
                activeTouch = touch.fingerId;
            }

            if (touch.fingerId != activeTouch) continue;

            if (touch.phase == TouchPhase.Moved)
                ApplyLook(touch.deltaPosition);

            if (touch.phase == TouchPhase.Ended ||
                touch.phase == TouchPhase.Canceled)
                activeTouch = -1;
        }
    }

    void ApplyLook(Vector2 delta)
    {
        if (delta.sqrMagnitude < 0.01f) return;
        yawOffset += delta.x * sensitivity;
        pitchOffset -= delta.y * sensitivity;
        lastLookTime = Time.unscaledTime;
    }
}
