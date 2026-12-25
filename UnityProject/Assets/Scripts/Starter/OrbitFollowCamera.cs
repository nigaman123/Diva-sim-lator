using UnityEngine;

public sealed class OrbitFollowCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float distance = 5.2f;
    [SerializeField] float height = 1.6f;
    [SerializeField] float sensitivity = 0.18f;
    [SerializeField] float smooth = 12f;
    float yaw;
    float pitch = 15f;
    int activeTouch = -1;
    Vector2 lastTouch;

    public void SetTarget(Transform value) => target = value;

    void LateUpdate()
    {
        ReadLookInput();
        if (target == null) return;
        pitch = Mathf.Clamp(pitch, -8f, 62f);
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + Vector3.up * height;
        Vector3 desired = focus - rotation * Vector3.forward * distance;
        transform.position = Vector3.Lerp(transform.position, desired, smooth * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(focus - transform.position), smooth * Time.deltaTime);
    }

    void ReadLookInput()
    {
        if (Input.GetMouseButtonDown(0)) lastTouch = Input.mousePosition;
        if (Input.GetMouseButton(0) && !Application.isMobilePlatform)
        {
            Vector2 p = Input.mousePosition;
            Vector2 delta = p - lastTouch;
            if (lastTouch.x > Screen.width * 0.48f) ApplyLook(delta);
            lastTouch = p;
        }

        if (!Application.isMobilePlatform) return;
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.position.x < Screen.width * 0.48f) continue;
            if (t.phase == TouchPhase.Began) { activeTouch = t.fingerId; lastTouch = t.position; }
            else if (t.fingerId == activeTouch)
            {
                if (t.phase == TouchPhase.Moved) { ApplyLook(t.deltaPosition); lastTouch = t.position; }
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) activeTouch = -1;
            }
        }
    }

    void ApplyLook(Vector2 delta)
    {
        yaw += delta.x * sensitivity;
        pitch -= delta.y * sensitivity;
    }
}
