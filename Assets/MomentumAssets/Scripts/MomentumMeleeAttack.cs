// MomentumMeleeAttack.cs
//
// Implements the "Momentum is the Weapon" design pillar: a melee attack
// whose damage scales with how fast the player is currently moving.
// Reads speed from PlayerMovementController.Velocity (includes grapple pulls).
//
// SETUP:
//   1. Attach to the same "Player" GameObject as PlayerMovementController.
//   2. Assign "playerCamera" (used as the origin/direction of the attack).
//   3. Put enemies/bosses on "hittableLayer" and have them implement
//      IDamageable (see IDamageable.cs).
//
// INPUT: Fire2 (default: Right Mouse Button / Alt) to attack.

using System.Collections.Generic;
using System;
using UnityEngine;

[RequireComponent(typeof(PlayerMovementController))]
public class MomentumMeleeAttack : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerCamera;

    [Header("Attack Settings")]
    [SerializeField] private float baseDamage = 10f;
    [SerializeField] private float damagePerSpeedUnit = 2f;
    [SerializeField] private float attackRange = 2.5f;
    [SerializeField] private float attackRadius = 0.6f;
    [SerializeField] private float attackCooldown = 0.4f;
    [SerializeField] private LayerMask hittableLayer;

    private PlayerMovementController movement;
    private float cooldownTimer;
    private readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();

    // Events for sound/visual feedback (see PlayerFeedback).
    /// <summary>Fired on every swing with the damage it carries.</summary>
    public event Action<float> Swung;
    /// <summary>Fired for each target hit: (damage, hit point).</summary>
    public event Action<float, Vector3> HitLanded;
    /// <summary>Fired when a target blocked the hit (e.g. a Guardian's shield); the value is the hit point.</summary>
    public event Action<Vector3> HitBlocked;

    /// <summary>Damage a swing would deal right now (used by the HUD).</summary>
    public float PredictedDamage => baseDamage + (movement != null ? movement.Velocity.magnitude : 0f) * damagePerSpeedUnit;

    private void Awake()
    {
        movement = GetComponent<PlayerMovementController>();
    }

    private void Update()
    {
        if (PauseMenu.IsPaused)
        {
            return;
        }

        cooldownTimer -= Time.deltaTime;

        if (Input.GetButtonDown("Fire2") && cooldownTimer <= 0f)
        {
            //Debug.Log("Click");
            PerformAttack();
            cooldownTimer = attackCooldown;
        }
    }

    private void PerformAttack()
    {
        if (playerCamera == null)
        {
            Debug.LogWarning("MomentumMeleeAttack: playerCamera is not assigned.");
            return;
        }

        // Full 3D speed, so grapple pulls and dives count as momentum too.
        float damage = PredictedDamage;
        Swung?.Invoke(damage);

        Collider[] hits = Physics.OverlapSphere(
            playerCamera.position + playerCamera.forward * attackRange,
            attackRadius,
            hittableLayer,
            QueryTriggerInteraction.Ignore);

        hitThisSwing.Clear();
        foreach (Collider hitCollider in hits)
        {
            // Colliders are often on child objects (body parts), with the
            // IDamageable script on the root, so search up the hierarchy.
            IDamageable damageable = hitCollider.GetComponentInParent<IDamageable>();
            if (damageable == null || !hitThisSwing.Add(damageable))
            {
                continue; // not damageable, or already hit by this swing via another collider
            }

            Vector3 hitPoint = hitCollider.ClosestPoint(playerCamera.position);

            // Shields can stop slow hits outright.
            IBlockable blocker = hitCollider.GetComponentInParent<IBlockable>();
            if (blocker != null && blocker.TryBlock(damage, transform.position))
            {
                HitBlocked?.Invoke(hitPoint);
                continue;
            }

            damageable.TakeDamage(damage, hitPoint);
            HitLanded?.Invoke(damage, hitPoint);
        }
    }

    // Lets you see the attack's reach in the Scene view while tuning values.
    private void OnDrawGizmosSelected()
    {
        if (playerCamera == null)
        {
            return;
        }

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(playerCamera.position + playerCamera.forward * attackRange, attackRadius);
    }
}
