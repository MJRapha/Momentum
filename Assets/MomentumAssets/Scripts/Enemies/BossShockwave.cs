// BossShockwave.cs
//
// The Warden's slam: a glowing ring that expands along the ground. As the
// ring's edge passes the player it deals damage once - unless the player is
// in the air (so: jump over it).

using UnityEngine;

public class BossShockwave : MonoBehaviour
{
    private const float ExpandTime = 0.6f;   // seconds to reach full radius
    private const float RingWidth = 1.2f;    // how thick the damaging edge is
    private const float AirClearance = 0.6f; // feet this far above the ground dodge it

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private float maxRadius;
    private float damage;
    private float age;
    private bool hitPlayer;
    private PlayerHealth player;
    private PlayerMovementController playerMovement;

    public static void Spawn(Vector3 center, float radius, float damage)
    {
        GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        ring.name = "BossShockwave";
        Object.DestroyImmediate(ring.GetComponent<Collider>()); // damage is checked by distance
        ring.transform.position = center + Vector3.up * 0.05f;
        ring.transform.localScale = new Vector3(0.1f, 0.02f, 0.1f);

        Renderer renderer = ring.GetComponent<Renderer>();
        renderer.sharedMaterial = RuntimeMaterials.Lit;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        Color color = new Color(1f, 0.55f, 0.15f);
        block.SetColor(BaseColorId, color);
        block.SetColor(ColorId, color);
        renderer.SetPropertyBlock(block);

        BossShockwave wave = ring.AddComponent<BossShockwave>();
        wave.maxRadius = radius;
        wave.damage = damage;
        wave.player = FindFirstObjectByType<PlayerHealth>();
        wave.playerMovement = wave.player != null ? wave.player.GetComponent<PlayerMovementController>() : null;
    }

    private void Update()
    {
        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / ExpandTime);
        float radius = Mathf.Lerp(0.5f, maxRadius, t);

        // A cylinder of scale 1 has a 0.5 radius, so scale = diameter.
        transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);

        if (!hitPlayer && player != null && !player.IsDead)
        {
            Vector3 offset = player.transform.position - transform.position;
            float horizontal = new Vector3(offset.x, 0f, offset.z).magnitude;
            bool onEdge = Mathf.Abs(horizontal - radius) <= RingWidth;
            bool grounded = offset.y < AirClearance && (playerMovement == null || playerMovement.IsGrounded);
            if (onEdge && grounded)
            {
                hitPlayer = true;
                player.TakeDamage(damage, player.transform.position);
            }
        }

        if (t >= 1f)
        {
            Destroy(gameObject);
        }
    }
}
