// EnemyShooter.cs
//
// Ranged enemy. Keeps its distance: backs off when the player gets close,
// closes in when the player is too far or out of sight. When it has a clear
// shot it winds up (color shifts toward yellow) and fires a slow projectile
// at where the player is. Moving fast dodges the shots; standing still
// gets you hit.

using UnityEngine;

public class EnemyShooter : EnemyBase
{
    [Header("Ranged Attack")]
    [SerializeField] private float minDistance = 7f;        // backs off when closer than this
    [SerializeField] private float maxShootDistance = 22f;  // approaches when further than this
    [SerializeField] private float windUpTime = 0.6f;
    [SerializeField] private float fireCooldown = 2f;
    [SerializeField] private float projectileSpeed = 18f;
    [SerializeField] private float projectileDamage = 12f;
    [SerializeField] private Material projectileMaterial;

    private float windUpTimer = -1f; // < 0 means not winding up
    private float cooldownTimer = 1f;

    protected override void Think()
    {
        cooldownTimer -= Time.deltaTime;

        if (windUpTimer >= 0f)
        {
            StopMoving();
            FacePlayer();
            windUpTimer += Time.deltaTime;
            SetTelegraph(windUpTimer / windUpTime);
            if (windUpTimer >= windUpTime)
            {
                Fire();
            }
            return;
        }

        float distance = DistanceToPlayer();
        bool canSee = HasLineOfSight();

        if (distance < minDistance)
        {
            // Too close: back away from the player.
            Vector3 away = transform.position - playerTransform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.001f)
            {
                away = -transform.forward;
            }
            MoveTo(transform.position + away.normalized * 5f);
        }
        else if (distance > maxShootDistance || !canSee)
        {
            MoveTo(playerTransform.position);
        }
        else
        {
            StopMoving();
            FacePlayer();
            if (cooldownTimer <= 0f)
            {
                windUpTimer = 0f; // start the wind-up
                PlaySound(SfxLibrary.EnemyWindUp, 0.5f);
            }
        }
    }

    private void Fire()
    {
        windUpTimer = -1f;
        SetTelegraph(0f);
        cooldownTimer = fireCooldown;

        if (!HasLineOfSight())
        {
            return; // player ducked behind cover during the wind-up
        }

        Vector3 origin = EyePosition + transform.forward * 0.7f;
        Vector3 direction = PlayerCenter - origin;
        EnemyProjectile.Spawn(origin, direction, projectileSpeed, projectileDamage, projectileMaterial);
        PlaySound(SfxLibrary.EnemyShoot, 0.8f);
    }

    protected override void OnStaggered()
    {
        windUpTimer = -1f;
        cooldownTimer = Mathf.Max(cooldownTimer, 0.5f);
    }

    protected override void OnPlayerUnavailable()
    {
        windUpTimer = -1f;
        SetTelegraph(0f);
    }
}
