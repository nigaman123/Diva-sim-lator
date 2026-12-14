using System.Collections;
using UnityEngine;

/// <summary>
/// A playful, non-realistic streetlight wobble for light arcade contact.
/// The pole only springs slightly and returns upright; it does not topple.
/// </summary>
public sealed class DivaWobblePole : MonoBehaviour
{
    bool animating;
    Quaternion uprightRotation;

    void Awake()
    {
        uprightRotation = transform.rotation;
    }

    public void Bump(Vector3 direction)
    {
        if (animating) return;
        Vector3 flat = direction;
        flat.y = 0f;
        if (flat.sqrMagnitude < 0.001f) flat = transform.forward;
        flat.Normalize();

        Vector3 axis = Vector3.Cross(Vector3.up, flat).normalized;
        if (axis.sqrMagnitude < 0.001f) axis = Vector3.right;
        StartCoroutine(Wobble(axis));
    }

    IEnumerator Wobble(Vector3 axis)
    {
        animating = true;
        const float duration = 0.9f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float envelope = 1f - t;
            float angle = Mathf.Sin(t * Mathf.PI * 5f) * 8f * envelope;
            transform.rotation = Quaternion.AngleAxis(angle, axis) * uprightRotation;
            yield return null;
        }
        transform.rotation = uprightRotation;
        animating = false;
    }
}
