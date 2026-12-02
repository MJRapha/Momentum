// EnemyProjectile.cs
//
// A simple straight-flying projectile fired by EnemyShooter. Uses a sphere
// cast each frame (no Rigidbody), damages the player on contact and is
// destroyed when it hits anything solid. Passes through other enemies.

using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    private const float Radius = 0.25f;

    private Vector3 direction;
    private float speed;
    private float damage;
    private float lifetime = 5f;
    private int hitMask;

    public static EnemyProjectile Spawn(Vector3 position, Vector3 direction, float speed, float damage, Material material)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "EnemyProjectile";
        Object.Destroy(go.GetComponent<Collider>()); // hits are detected by sphere cast instead
        go.transform.position = position;
        go.transform.localScale = Vector3.one * (Radius * 2f);
        if (material != null)
        {
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        EnemyProjectile projectile = go.AddComponent<EnemyProjectile>();
        projectile.direction = direction.normalized;
        projectile.speed = speed;
        projectile.damage = damage;
        projectile.hitMask = ~LayerMask.GetMask("Hittable"); // fly through enemies
        return projectile;
    }

    private void Update()
    {
        lifetime -= Time.deltaTime;
        if (lifetime <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        float step = speed * Time.deltaTime;
        if (Physics.SphereCast(transform.position, Radius, direction, out RaycastHit hit, step, hitMask, QueryTriggerInteraction.Ignore))
        {
            PlayerHealth player = hit.collider.GetComponentInParent<PlayerHealth>();
            if (player != null)
            {
                player.TakeDamage(damage, hit.point);
            }

            Sfx.PlayAt(SfxLibrary.ProjectileImpact, hit.point, 0.7f);
            Renderer body = GetComponent<Renderer>();
            Fx.Debris(hit.point, body != null ? body.sharedMaterial : null, new Color(1f, 0.85f, 0.2f), 5, 4f, 0.1f, 0.4f);
            Destroy(gameObject);
            return;
        }

        transform.position += direction * step;
    }
}
