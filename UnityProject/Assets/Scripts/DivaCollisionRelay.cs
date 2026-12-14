using UnityEngine;

/// <summary>Forwards CharacterController obstacle contacts to the world vehicle-crash handler.</summary>
public sealed class DivaCollisionRelay : MonoBehaviour
{
    public DivaWorldBootstrap Owner;

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (Owner != null && hit != null)
            Owner.HandleControllerCollision(hit);
    }
}
