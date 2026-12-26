using UnityEngine;

public sealed class OrbitFollowCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float distance = 4.2f;
    [SerializeField] float height = 1.28f;
    [SerializeField] float shoulderOffset = 0.32f;
    [SerializeField] float sensitivity = 0.18f;
    [SerializeField] float smooth = 12f;
    [SerializeField] float defaultPitch = 8f;
    float yawOffset;
    float pitchOffset;
    float lastLookTime;
    int activeTouch = -1;
    Vector2 lastMousePosition;

    public void SetTarget(Transform value) => target = value;

    void LateUpdate()
    {
        if (!target) return;
        ReadLookInput();
        float yaw = target.eulerAngles.y + yawOffset;
        float pitch = Mathf.Clamp(defaultPitch + pitchOffset, -8f, 55f);
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + Vector3.up * height;
        Vector3 desired = focus - rotation * Vector3.forward * distance + rotation * Vector3.right * shoulderOffset;
        transform.position = Vector3.Lerp(transform.position, desired, smooth * Time.unscaledDeltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(focus - transform.position), smooth * Time.unscaledDeltaTime);
    }

    void ReadLookInput()
    {
        if (!Application.isMobilePlatform)
        {
            if (Input.GetMouseButtonDown(0)) lastMousePosition = Input.mousePosition;
            if (Input.GetMouseButton(0))
            {
                Vector2 pos = Input.mousePosition;
                if (lastMousePosition.x >= Screen.width * 0.48f) ApplyLook(pos - lastMousePosition);
                lastMousePosition = pos;
            }
            return;
        }
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            bool jumpArea = t.position.x > Screen.width * 0.72f && t.position.y < Screen.height * 0.58f;
            if (t.phase == TouchPhase.Began && t.position.x >= Screen.width * 0.48f && !jumpArea) activeTouch = t.fingerId;
            if (t.fingerId != activeTouch) continue;
            if (t.phase == TouchPhase.Moved) ApplyLook(t.deltaPosition);
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) activeTouch = -1;
        }
    }

    void ApplyLook(Vector2 delta)
    {
        yawOffset += delta.x * sensitivity;
        pitchOffset -= delta.y * sensitivity;
        lastLookTime = Time.unscaledTime;
    }
}
