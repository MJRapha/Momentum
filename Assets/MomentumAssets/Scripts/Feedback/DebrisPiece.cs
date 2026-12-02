// DebrisPiece.cs
//
// One flying, tumbling, shrinking cube spawned by Fx.Debris. Removes itself
// when its lifetime ends.

using UnityEngine;

public class DebrisPiece : MonoBehaviour
{
    private const float Gravity = -25f;

    private Vector3 velocity;
    private Vector3 spin;
    private Vector3 startScale;
    private float lifetime;
    private float age;

    public void Init(Vector3 initialVelocity, float life)
    {
        velocity = initialVelocity;
        lifetime = Mathf.Max(0.05f, life);
        spin = Random.insideUnitSphere * 720f;
        startScale = transform.localScale;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age >= lifetime)
        {
            Destroy(gameObject);
            return;
        }

        velocity.y += Gravity * dt;
        transform.position += velocity * dt;
        transform.Rotate(spin * dt, Space.Self);
        transform.localScale = startScale * (1f - age / lifetime);
    }
}
