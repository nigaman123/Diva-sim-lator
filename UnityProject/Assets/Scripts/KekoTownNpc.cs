using UnityEngine;

/// <summary>Lightweight sidewalk pedestrian that walks a small loop and idles between legs.</summary>
[DisallowMultipleComponent]
public sealed class KekoTownNpc : MonoBehaviour
{
    Transform actor;
    KekoRiggedLocomotion locomotion;
    Vector3[] route;
    int targetIndex;
    float moveSpeed = .7f;
    float pauseRemaining;
    float phase;

    public void Configure(Vector3 spawnPosition, float startPhase, float speed)
    {
        actor = transform;
        actor.position = spawnPosition;
        phase = startPhase;
        moveSpeed = Mathf.Clamp(speed, .35f, 1.1f);
        route = new Vector3[4];
        float radius = 1.35f;
        for (int i = 0; i < route.Length; i++)
        {
            float angle = startPhase + i * Mathf.PI * .5f;
            route[i] = spawnPosition + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }
        targetIndex = 0;
        pauseRemaining = (startPhase % 1f) * 1.2f;
        locomotion = GetComponent<KekoRiggedLocomotion>();
        if (locomotion != null) locomotion.SetMotion(false, false, false, false, false);
    }

    void Update()
    {
        if (actor == null || route == null || route.Length == 0) return;
        if (pauseRemaining > 0f)
        {
            pauseRemaining -= Time.deltaTime;
            if (locomotion != null) locomotion.SetMotion(false, false, false, false, false);
            return;
        }

        Vector3 destination = route[targetIndex];
        destination.y = actor.position.y;
        Vector3 delta = destination - actor.position;
        if (delta.sqrMagnitude < .055f * .055f)
        {
            targetIndex = (targetIndex + 1) % route.Length;
            pauseRemaining = .55f + Mathf.Abs(Mathf.Sin(phase + targetIndex)) * 1.1f;
            if (locomotion != null) locomotion.SetMotion(false, false, false, false, false);
            return;
        }

        Vector3 direction = delta.normalized;
        actor.position = Vector3.MoveTowards(actor.position, destination, moveSpeed * Time.deltaTime);
        Quaternion facing = Quaternion.LookRotation(direction, Vector3.up);
        actor.rotation = Quaternion.Slerp(actor.rotation, facing, Time.deltaTime * 5f);
        if (locomotion != null) locomotion.SetMotion(true, false, false, false, false);
    }
}
