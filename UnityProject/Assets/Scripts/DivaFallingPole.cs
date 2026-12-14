using System.Collections;
using UnityEngine;

/// <summary>
/// Lightweight cartoon streetlight topple. The assembly leans over, rests briefly,
/// then smoothly returns upright so the street can be used again.
/// </summary>
public sealed class DivaFallingPole : MonoBehaviour
{
    bool isFallen;
    bool isAnimating;
    Quaternion uprightRotation;

    void Awake()
    {
        uprightRotation = transform.rotation;
    }

    public void Hit(Vector3 impactDirection)
    {
        if (isAnimating) return;
        Vector3 flatDirection = impactDirection;
        flatDirection.y = 0f;
        if (flatDirection.sqrMagnitude < 0.001f)
            flatDirection = transform.forward;
        flatDirection.Normalize();

        Vector3 rotationAxis = Vector3.Cross(Vector3.up, flatDirection).normalized;
        if (rotationAxis.sqrMagnitude < 0.001f)
            rotationAxis = Vector3.right;

        StartCoroutine(ToppleAndReset(rotationAxis));
    }

    IEnumerator ToppleAndReset(Vector3 axis)
    {
        isAnimating = true;
        Quaternion start = transform.rotation;
        Quaternion fallen = Quaternion.AngleAxis(82f, axis) * uprightRotation;

        float elapsed = 0f;
        const float fallDuration = 0.78f;
        while (elapsed < fallDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / fallDuration);
            float eased = t * t * (3f - 2f * t);
            transform.rotation = Quaternion.Slerp(start, fallen, eased);
            yield return null;
        }
        transform.rotation = fallen;
        isFallen = true;

        // A short pause makes the impact readable before the pole returns.
        yield return new WaitForSeconds(3.8f);

        elapsed = 0f;
        const float resetDuration = 1.15f;
        while (elapsed < resetDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / resetDuration);
            float eased = t * t * (3f - 2f * t);
            transform.rotation = Quaternion.Slerp(fallen, uprightRotation, eased);
            yield return null;
        }
        transform.rotation = uprightRotation;
        isFallen = false;
        isAnimating = false;
    }
}
