// EnemyBoss.cs
//
// "The Warden" - a big, slow boss for the end of a level.
//
// Attacks (each telegraphed by turning yellow):
//   - SLAM: winds up, then sends a ground shockwave ring outward. It only
//     hurts you if you're on the ground when it passes - JUMP over it.
//   - VOLLEY: fires a fan of projectiles at you - keep moving.
// At half health it ENRAGES: faster, attacks more often, and summons two
// Grunts. It never staggers (no stun-locking), but faster hits still deal
// more damage. The HUD shows its health bar while you fight it.
//
// SETUP: Momentum > Build Level 02 places it (scaled up, with materials for
// summoned Grunts and projectiles). Pair it with a BossBarrier to lock the
// exit until it dies.

using System;
using UnityEngine;

public class EnemyBoss : EnemyBase
{
    [Header("Boss")]
    [SerializeField] private string bossName = "THE WARDEN";
    [SerializeField] private float enrageAtHealthFraction = 0.5f;
    [SerializeField] private float keepDistance = 4f; // stops walking closer than this

    [Header("Slam (shockwave)")]
    [SerializeField] private float slamRange = 10f;       // starts a slam when the player is this close
    [SerializeField] private float slamRadius = 14f;      // how far the shockwave travels
    [SerializeField] private float slamDamage = 20f;
    [SerializeField] private float slamWindUp = 1.0f;
    [SerializeField] private float slamCooldown = 5.5f;

    [Header("Volley (projectiles)")]
    [SerializeField] private int volleyCount = 4;
    [SerializeField] private float volleySpread = 40f;    // total fan angle in degrees
    [SerializeField] private float volleySpeed = 16f;
    [SerializeField] private float volleyDamage = 10f;
    [SerializeField] private float volleyWindUp = 0.7f;
    [SerializeField] private float volleyCooldown = 4.5f;
    [SerializeField] private Material projectileMaterial;

    [Header("Summons (on enrage)")]
    [SerializeField] private int summonCount = 2;
    [SerializeField] private Material summonBodyMaterial;
    [SerializeField] private Material summonEyeMaterial;

    private enum State { Chase, SlamWindUp, VolleyWindUp }

    /// <summary>The boss of the current level, if any (the HUD shows its health bar).</summary>
    public static EnemyBoss Current { get; private set; }

    public string BossName => bossName;
    public bool IsEnraged { get; private set; }

    /// <summary>Fired when this boss dies.</summary>
    public event Action Defeated;

    private State state = State.Chase;
    private float stateTimer;
    private float slamCooldownTimer = 2f;
    private float volleyCooldownTimer = 1.5f;
    private float cooldownScale = 1f;

    protected override float EyeHeight => 1.5f * transform.localScale.y;

    protected override void Awake()
    {
        // A boss is heavy: barely pushed around and never interrupted.
        knockbackPerDamage = 0.02f;
        minDamageToStagger = float.MaxValue;
        base.Awake();
        Current = this;
    }

    private void OnDestroy()
    {
        if (Current == this)
        {
            Current = null;
        }
    }

    protected override void Think()
    {
        float dt = Time.deltaTime;
        slamCooldownTimer -= dt;
        volleyCooldownTimer -= dt;

        if (!IsEnraged && HealthFraction <= enrageAtHealthFraction)
        {
            Enrage();
        }

        switch (state)
        {
            case State.SlamWindUp:
                StopMoving();
                stateTimer += dt;
                SetTelegraph(stateTimer / slamWindUp);
                if (stateTimer >= slamWindUp)
                {
                    Slam();
                }
                return;

            case State.VolleyWindUp:
                StopMoving();
                FacePlayer();
                stateTimer += dt;
                SetTelegraph(stateTimer / volleyWindUp);
                if (stateTimer >= volleyWindUp)
                {
                    FireVolley();
                }
                return;
        }

        float distance = DistanceToPlayer();
        if (distance <= slamRange && slamCooldownTimer <= 0f)
        {
            StartAttack(State.SlamWindUp);
        }
        else if (volleyCooldownTimer <= 0f && HasLineOfSight())
        {
            StartAttack(State.VolleyWindUp);
        }
        else if (distance > keepDistance)
        {
            MoveTo(playerTransform.position);
        }
        else
        {
            StopMoving();
            FacePlayer();
        }
    }

    private void StartAttack(State attack)
    {
        state = attack;
        stateTimer = 0f;
        PlaySound(SfxLibrary.EnemyWindUp, 1f);
    }

    private void Slam()
    {
        state = State.Chase;
        SetTelegraph(0f);
        slamCooldownTimer = slamCooldown * cooldownScale;

        PlaySound(SfxLibrary.BossSlam, 1f);
        if (DistanceToPlayer() < slamRadius)
        {
            CameraEffects.Shake(0.5f);
        }
        BossShockwave.Spawn(transform.position, slamRadius, slamDamage);
    }

    private void FireVolley()
    {
        state = State.Chase;
        SetTelegraph(0f);
        volleyCooldownTimer = volleyCooldown * cooldownScale;

        Vector3 origin = EyePosition + transform.forward * (0.8f * transform.localScale.z);
        Vector3 aim = (PlayerCenter - origin).normalized;
        for (int i = 0; i < volleyCount; i++)
        {
            float t = volleyCount > 1 ? i / (float)(volleyCount - 1) - 0.5f : 0f;
            Vector3 direction = Quaternion.AngleAxis(t * volleySpread, Vector3.up) * aim;
            EnemyProjectile.Spawn(origin, direction, volleySpeed, volleyDamage, projectileMaterial);
        }
        PlaySound(SfxLibrary.EnemyShoot, 1f);
    }

    private void Enrage()
    {
        IsEnraged = true;
        cooldownScale = 0.8f; // attacks come 20% more often
        if (agent != null)
        {
            agent.speed *= 1.4f;
        }

        PlaySound(SfxLibrary.BossRoar, 1f);
        CameraEffects.Shake(0.4f);
        Fx.FloatingText(transform.position + Vector3.up * (2.6f * transform.localScale.y), "ENRAGED!", new Color(1f, 0.3f, 0.2f), 0.09f);

        for (int i = 0; i < summonCount; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            Vector3 spot = transform.position + transform.right * side * 4f + transform.forward * 2f;
            EnemySpawner.SpawnGrunt("Warden_Summon_" + (i + 1), spot, transform.rotation, summonBodyMaterial, summonEyeMaterial);
        }
    }

    protected override void OnStaggered()
    {
        // Never called (bosses don't stagger), but keep attacks consistent if that changes.
        state = State.Chase;
        SetTelegraph(0f);
    }

    protected override void OnPlayerUnavailable()
    {
        state = State.Chase;
        SetTelegraph(0f);
    }

    protected override void OnDied()
    {
        CameraEffects.Shake(0.7f);
        Defeated?.Invoke();
    }
}
