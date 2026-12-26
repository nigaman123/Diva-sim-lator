using UnityEngine;

public sealed class OrbitFollowCamera : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float distance = 5f;
    [SerializeField] float height = 1.28f;
    [SerializeField] float shoulderOffset = 0.18f;
    [SerializeField] float sensitivity = 0.18f;
    [SerializeField] float smooth = 14f;
    [SerializeField] float defaultPitch = 20f;
    [SerializeField] float collisionRadius = 0.22f;
    [SerializeField] float collisionPadding = 0.16f;
    [SerializeField] float minimumDistance = 0.55f;
    [SerializeField] LayerMask collisionMask = ~0;

    float yawOffset;
    float pitchOffset;
    int activeTouch = -1;
    Vector2 lastMousePosition;
    bool snapNextFrame;

    public void SetTarget(Transform value) => target = value;

    public void Configure(float followDistance, float targetHeight, float pitchDegrees)
    {
        distance = Mathf.Max(1f, followDistance);
        height = Mathf.Max(0.5f, targetHeight);
        defaultPitch = Mathf.Clamp(pitchDegrees, 5f, 45f);
    }

    void LateUpdate()
    {
        if (!target) return;

        ReadLookInput();

        float yaw = target.eulerAngles.y + yawOffset;
        float pitch = Mathf.Clamp(defaultPitch + pitchOffset, 5f, 45f);
        Quaternion orbitRotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 focus = target.position + Vector3.up * height;
        Vector3 desired = focus
            - orbitRotation * Vector3.forward * distance
            + orbitRotation * Vector3.right * shoulderOffset;

        bool snap = snapNextFrame;
        snapNextFrame = false;
        transform.position = ResolveCameraCollision(focus, desired, snap);
        Vector3 lookDirection = focus - transform.position;
        if (lookDirection.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(lookDirection, Vector3.up);
    }

    public void SnapToTarget() => snapNextFrame = true;

    Vector3 ResolveCameraCollision(Vector3 focus, Vector3 desiredPosition, bool snap)
    {
        Vector3 toDesired = desiredPosition - focus;
        float castDistance = toDesired.magnitude;
        if (castDistance <= 0.001f) return desiredPosition;

        Vector3 direction = toDesired / castDistance;
        RaycastHit[] hits = Physics.SphereCastAll(
            focus, collisionRadius, direction, castDistance, collisionMask,
            QueryTriggerInteraction.Ignore);

        float allowedDistance = castDistance;
        foreach (RaycastHit hit in hits)
        {
            Transform hitTransform = hit.collider != null ? hit.collider.transform : null;
            if (hitTransform == null) continue;

            // Ignore the player's own CharacterController and model colliders.
            if (hitTransform == target || hitTransform.IsChildOf(target)) continue;

            allowedDistance = Mathf.Min(allowedDistance, Mathf.Max(minimumDistance, hit.distance - collisionPadding));
        }

        Vector3 safeDesired = focus + direction * allowedDistance;
        Vector3 candidate = snap ? safeDesired : Vector3.Lerp(transform.position, safeDesired, smooth * Time.unscaledDeltaTime);

        // Re-check the smoothed path so camera interpolation cannot pass through a wall.
        Vector3 fromFocus = candidate - focus;
        float candidateDistance = fromFocus.magnitude;
        if (candidateDistance <= 0.001f) return safeDesired;

        RaycastHit[] currentHits = Physics.SphereCastAll(
            focus, collisionRadius, fromFocus / candidateDistance, candidateDistance,
            collisionMask, QueryTriggerInteraction.Ignore);

        foreach (RaycastHit hit in currentHits)
        {
            Transform hitTransform = hit.collider != null ? hit.collider.transform : null;
            if (hitTransform == null || hitTransform == target || hitTransform.IsChildOf(target)) continue;
            float safeDistance = Mathf.Max(minimumDistance, hit.distance - collisionPadding);
            if (safeDistance < candidateDistance)
                candidateDistance = safeDistance;
        }

        return focus + (fromFocus.normalized * candidateDistance);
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
            bool jumpArea = touch.position.x > Screen.width * 0.72f &&
                            touch.position.y < Screen.height * 0.58f;

            if (touch.phase == TouchPhase.Began &&
                touch.position.x >= Screen.width * 0.48f &&
                !jumpArea && activeTouch == -1)
                activeTouch = touch.fingerId;

            if (touch.fingerId != activeTouch) continue;

            if (touch.phase == TouchPhase.Moved)
                ApplyLook(touch.deltaPosition);

            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                activeTouch = -1;
        }
    }

    void ApplyLook(Vector2 delta)
    {
        yawOffset += delta.x * sensitivity;
        pitchOffset = Mathf.Clamp(pitchOffset - delta.y * sensitivity,
            5f - defaultPitch, 45f - defaultPitch);
    }
}