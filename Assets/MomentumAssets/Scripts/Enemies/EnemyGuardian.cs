// EnemyGuardian.cs
//
// A Grunt with a big shield on its front. It's slower and tougher, and the
// shield teaches "speed is your weapon":
//   - A SLOW hit from the front is BLOCKED (clang, no damage).
//   - A FAST hit from the front (damage >= shieldBreakDamage, i.e. coming in
//     at roughly 12+ m/s from a slide, dash or grapple) SHATTERS the shield.
//   - It turns slowly, so you can also dash around and hit its side or back.
// Without its shield it's just a tough Grunt.
//
// The shield is built from code in Awake; the rest of the enemy is set up
// like any other (Momentum > Build Level 02 places Guardians).

using UnityEngine;

public class EnemyGuardian : EnemyGrunt, IBlockable
{
    [Header("Shield")]
    [SerializeField] private float shieldBreakDamage = 35f; // a hit this strong from the front breaks the shield
    [SerializeField] private float shieldAngle = 70f;       // how far around the front the shield covers (degrees)
    [SerializeField] private Color shieldColor = new Color(0.55f, 0.7f, 0.9f);

    private GameObject shield;
    private bool shieldIntact = true;

    public bool HasShield => shieldIntact;

    protected override void Awake()
    {
        BuildShield(); // before base.Awake so the shield flashes and telegraphs with the body
        base.Awake();
    }

    public bool TryBlock(float damage, Vector3 attackerPosition)
    {
        if (!shieldIntact || IsDead || !IsInFront(attackerPosition, shieldAngle) || damage >= shieldBreakDamage)
        {
            return false; // no shield, hit from the side/back, or strong enough to break it
        }

        Vector3 shieldPoint = shield.transform.position;
        Sfx.PlayAt(SfxLibrary.ShieldBlock, shieldPoint, 0.9f);
        Fx.Debris(shieldPoint, null, new Color(1f, 0.9f, 0.6f), 6, 5f, 0.08f, 0.3f);
        Fx.FloatingText(shieldPoint + Vector3.up * 0.6f, "BLOCKED", new Color(0.75f, 0.85f, 1f), 0.05f);
        isAggro = true;
        return true;
    }

    protected override void OnBeforeDamage(ref float amount, Vector3 hitPoint)
    {
        // A hit that got past TryBlock from the front must have been strong enough to break the shield.
        if (shieldIntact && playerTransform != null && IsInFront(playerTransform.position, shieldAngle))
        {
            BreakShield();
        }
    }

    private void BreakShield()
    {
        shieldIntact = false;
        Vector3 shieldPoint = shield.transform.position;
        shield.SetActive(false); // hidden, not destroyed (the base class keeps its renderer for color effects)

        Sfx.PlayAt(SfxLibrary.ShieldBreak, shieldPoint, 1f);
        Fx.Debris(shieldPoint, null, shieldColor, 14, 8f, 0.18f);
        Fx.FloatingText(shieldPoint + Vector3.up * 0.8f, "SHIELD BROKEN!", new Color(1f, 0.6f, 0.2f), 0.06f);
        CameraEffects.Shake(0.3f);
    }

    private void BuildShield()
    {
        shield = GameObject.CreatePrimitive(PrimitiveType.Cube);
        shield.name = "Shield";
        DestroyImmediate(shield.GetComponent<Collider>()); // blocking is by angle, not by collider
        shield.transform.SetParent(transform, false);
        shield.transform.localPosition = new Vector3(0f, 1.1f, 0.75f);
        shield.transform.localScale = new Vector3(1.4f, 1.8f, 0.15f);
        shield.layer = gameObject.layer;

        // Give the shield its own material so the base class reads the right base color.
        Renderer body = GetComponentInChildren<Renderer>();
        Renderer renderer = shield.GetComponent<Renderer>();
        Material source = body != null && body != renderer ? body.sharedMaterial : null;
        {
            Material material = new Material(RuntimeMaterials.OrLit(source));
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", shieldColor);
            if (material.HasProperty("_Color")) material.SetColor("_Color", shieldColor);
            renderer.sharedMaterial = material;
        }
    }
}
