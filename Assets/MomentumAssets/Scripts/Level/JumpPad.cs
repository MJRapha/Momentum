// JumpPad.cs
//
// Launches the player into the air when they step on it: straight up by
// "upSpeed" plus "forwardSpeed" along the pad's forward (blue) axis.
// Refreshes the double jump, so you can still adjust in the air.
//
// SETUP: a GameObject with a Collider set to "Is Trigger" and this script.
// Rotate it so the blue arrow points where the player should fly.

using UnityEngine;

[RequireComponent(typeof(Collider))]
public class JumpPad : MonoBehaviour
{
    [SerializeField] private float upSpeed = 22f;      // ~10 m high with the default gravity
    [SerializeField] private float forwardSpeed = 8f;

    private float cooldownUntil;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time < cooldownUntil)
        {
            return;
        }

        PlayerMovementController movement = other.GetComponentInParent<PlayerMovementController>();
        if (movement == null || !movement.enabled)
        {
            return;
        }

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        movement.Launch(Vector3.up * upSpeed + forward * forwardSpeed);
        cooldownUntil = Time.time + 0.3f;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Gizmos.DrawLine(transform.position, transform.position + (Vector3.up * upSpeed + forward * forwardSpeed) * 0.3f);
    }
}
