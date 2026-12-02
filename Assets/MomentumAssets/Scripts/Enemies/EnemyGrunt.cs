// EnemyGrunt.cs
//
// Melee enemy. Runs at the player and, once in range, winds up a swing
// (its color shifts toward yellow during the wind-up), then strikes.
// The wind-up is the player's window to dodge away or hit first: any hit
// staggers the grunt and cancels the swing.
//
// Slightly slower than the player's sprint, so keeping momentum up lets
// you outrun grunts and pick your moment to dive back in.

using UnityEngine;

public class EnemyGrunt : EnemyBase
{
    [Header("Melee Attack")]
    [SerializeField] private float attackRange = 2f;
    [SerializeField] private float attackDamage = 15f;
    [SerializeField] private float windUpTime = 0.5f;
    [SerializeField] private float attackCooldown = 1.2f;
    [SerializeField] private float attackAngle = 70f; // player must be within this angle in front

    private float windUpTimer = -1f; // < 0 means not winding up
    private float cooldownTimer;

    protected override void Think()
    {
        cooldownTimer -= Time.deltaTime;

        if (windUpTimer >= 0f)
        {
            FacePlayer();
            windUpTimer += Time.deltaTime;
            SetTelegraph(windUpTimer / windUpTime);
            if (windUpTimer >= windUpTime)
            {
                Strike();
            }
            return;
        }

        float distance = DistanceToPlayer();
        if (distance <= attackRange)
        {
            StopMoving();
            FacePlayer();
            if (cooldownTimer <= 0f)
            {
                windUpTimer = 0f; // start the wind-up
                PlaySound(SfxLibrary.EnemyWindUp, 0.6f);
            }
        }
        else
        {
            MoveTo(playerTransform.position);
        }
    }

    private void Strike()
    {
        windUpTimer = -1f;
        SetTelegraph(0f);
        cooldownTimer = attackCooldown;

        // The swing only lands if the player is still close and in front.
        Vector3 toPlayer = playerTransform.position - transform.position;
        toPlayer.y = 0f;
        bool inReach = toPlayer.magnitude <= attackRange + 0.5f;
        bool inFront = Vector3.Angle(transform.forward, toPlayer) <= attackAngle;

        if (inReach && inFront)
        {
            player.TakeDamage(attackDamage, transform.position + Vector3.up);
        }
    }

    protected override void OnStaggered()
    {
        windUpTimer = -1f;
        cooldownTimer = Mathf.Max(cooldownTimer, 0.4f);
    }

    protected override void OnPlayerUnavailable()
    {
        windUpTimer = -1f;
        SetTelegraph(0f);
    }
}
