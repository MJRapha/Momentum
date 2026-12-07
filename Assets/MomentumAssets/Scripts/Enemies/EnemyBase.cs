// EnemyBase.cs
//
// Shared logic for every enemy type:
//   - Health; implements IDamageable so the player's momentum attack hits it.
//   - Knockback that scales with the damage taken (faster hits = bigger
//     launches) plus a short stagger that interrupts the enemy's attack.
//   - White hit flash, and a "telegraph" color that fades in while the
//     enemy winds up an attack so the player can react.
//   - Aggro: notices the player within detectionRange with line of sight,
//     gives up beyond loseInterestRange or when the player dies.
//   - Path-finding with a NavMeshAgent (added automatically). Requires a
//     NavMesh in the scene; see NavMeshBaker.
//
// Subclasses (EnemyGrunt, EnemyShooter) only implement Think(), the
// per-frame decision of what to do while chasing the player.
//
// SETUP: root GameObject with a Collider, on the "Hittable" layer, with its
// pivot at the feet. (Momentum > Add Enemies To Scene builds them.)

using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(Collider))]
public abstract class EnemyBase : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] protected float maxHealth = 40f;

    [Header("Movement")]
    [SerializeField] protected float moveSpeed = 5f;
    [SerializeField] protected float stoppingDistance = 1.5f;
    [SerializeField] protected float turnSpeed = 720f; // degrees per second

    [Header("Senses")]
    [SerializeField] protected float detectionRange = 25f;
    [SerializeField] protected float loseInterestRange = 45f;
    [SerializeField] protected LayerMask sightBlockers; // defaults to Ground + Wall

    [Header("Hit Reaction")]
    [SerializeField] protected float knockbackPerDamage = 0.25f;
    [SerializeField] protected float maxKnockbackSpeed = 20f;
    [SerializeField] protected float staggerTime = 0.35f;
    [SerializeField] protected float minDamageToStagger = 0f; // weaker hits still hurt but don't interrupt

    [Header("Feedback")]
    [SerializeField] private Color telegraphColor = new Color(1f, 0.9f, 0.2f);

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"); // URP Lit
    private static readonly int ColorId = Shader.PropertyToID("_Color");         // Built-in

    protected NavMeshAgent agent;
    protected PlayerHealth player;
    protected Transform playerTransform;
    protected bool isAggro;

    private float health;
    private bool isDead;
    private float staggerTimer;
    private Vector3 knockbackVelocity;

    private Renderer[] renderers;
    private Color[] baseColors;
    private MaterialPropertyBlock propertyBlock;
    private float flashTimer;
    private float telegraphAmount;

    /// <summary>Fired whenever any enemy dies (LevelManager counts kills with it).</summary>
    public static event System.Action<EnemyBase> AnyEnemyDied;

    public float Health => health;
    public float MaxHealth => maxHealth;
    public bool IsDead => isDead;
    public float HealthFraction => maxHealth > 0f ? Mathf.Clamp01(health / maxHealth) : 0f;
    /// <summary>True once the enemy has noticed the player (and while it keeps chasing).</summary>
    public bool IsEngaged => isAggro;

    protected bool AgentReady => agent != null && agent.enabled && agent.isOnNavMesh;
    protected virtual float EyeHeight => 1.5f;
    protected Vector3 EyePosition => transform.position + Vector3.up * EyeHeight;
    protected Vector3 PlayerCenter => playerTransform.position + Vector3.up;

    // ---------------- Lifecycle ----------------

    protected virtual void Awake()
    {
        health = maxHealth;

        if (sightBlockers.value == 0)
        {
            sightBlockers = LayerMask.GetMask("Ground", "Wall");
        }

        renderers = GetComponentsInChildren<Renderer>();
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            baseColors[i] = ReadBaseColor(renderers[i].sharedMaterial);
        }
        propertyBlock = new MaterialPropertyBlock();
    }

    protected virtual void Start()
    {
        player = FindFirstObjectByType<PlayerHealth>();
        playerTransform = player != null ? player.transform : null;

        // Added here (not in the scene) so it is created after NavMeshBaker
        // has built the NavMesh in its Awake.
        agent = GetComponent<NavMeshAgent>();
        if (agent == null)
        {
            agent = gameObject.AddComponent<NavMeshAgent>();
        }
        agent.speed = moveSpeed;
        agent.acceleration = 30f;
        agent.angularSpeed = turnSpeed;
        agent.stoppingDistance = stoppingDistance;
        agent.radius = 0.5f;
        agent.height = 2f;
        agent.baseOffset = 0f;

        if (!agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }
            else
            {
                Debug.LogWarning($"{name}: not on a NavMesh. Add a NavMeshBaker to the scene " +
                                 "(Momentum > Add Enemies To Scene) and put the enemy on the floor.");
            }
        }
    }

    private void Update()
    {
        if (isDead)
        {
            return;
        }

        UpdateColors();

        if (!AgentReady)
        {
            return;
        }

        if (staggerTimer > 0f)
        {
            UpdateStagger();
            return;
        }

        if (player == null || player.IsDead)
        {
            isAggro = false;
            StopMoving();
            OnPlayerUnavailable();
            return;
        }

        UpdateAggro();
        if (isAggro)
        {
            Think();
        }
        else
        {
            StopMoving();
        }
    }

    /// <summary>Decide what to do this frame while aggroed on a living player.</summary>
    protected abstract void Think();

    /// <summary>Called when the player is dead or missing; cancel attacks here.</summary>
    protected virtual void OnPlayerUnavailable() { }

    /// <summary>Called when hit; cancel any wind-up here.</summary>
    protected virtual void OnStaggered() { }

    /// <summary>Lets subclasses change incoming damage (e.g. a shield breaking). Set amount to 0 to ignore the hit.</summary>
    protected virtual void OnBeforeDamage(ref float amount, Vector3 hitPoint) { }

    /// <summary>Called once when the enemy dies.</summary>
    protected virtual void OnDied() { }

    // ---------------- Senses & movement helpers ----------------

    private void UpdateAggro()
    {
        float distance = DistanceToPlayer();
        if (!isAggro)
        {
            if (distance <= detectionRange && HasLineOfSight())
            {
                isAggro = true;
            }
        }
        else if (distance > loseInterestRange)
        {
            isAggro = false;
        }
    }

    protected float DistanceToPlayer()
    {
        return Vector3.Distance(transform.position, playerTransform.position);
    }

    protected bool HasLineOfSight()
    {
        return !Physics.Linecast(EyePosition, PlayerCenter, sightBlockers, QueryTriggerInteraction.Ignore);
    }

    protected void MoveTo(Vector3 destination)
    {
        agent.isStopped = false;
        agent.SetDestination(destination);
    }

    protected void StopMoving()
    {
        if (AgentReady && agent.hasPath)
        {
            agent.ResetPath();
        }
    }

    protected void FacePlayer()
    {
        FacePlayer(turnSpeed);
    }

    protected void FacePlayer(float degreesPerSecond)
    {
        Vector3 direction = playerTransform.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.001f)
        {
            return;
        }

        Quaternion target = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, degreesPerSecond * Time.deltaTime);
    }

    /// <summary>True if 'worldPoint' is within 'maxAngle' degrees of where this enemy faces.</summary>
    protected bool IsInFront(Vector3 worldPoint, float maxAngle)
    {
        Vector3 toPoint = worldPoint - transform.position;
        toPoint.y = 0f;
        return toPoint.sqrMagnitude < 0.0001f || Vector3.Angle(transform.forward, toPoint) <= maxAngle;
    }

    /// <summary>Plays a sound at this enemy's position (3D).</summary>
    protected void PlaySound(AudioClip clip, float volume = 1f)
    {
        Sfx.PlayAt(clip, transform.position + Vector3.up, volume);
    }

    /// <summary>0 = normal color, 1 = full warning color (attack about to land).</summary>
    protected void SetTelegraph(float amount)
    {
        telegraphAmount = Mathf.Clamp01(amount);
    }

    // ---------------- Damage ----------------

    public void TakeDamage(float amount, Vector3 hitPoint)
    {
        if (isDead || amount <= 0f)
        {
            return;
        }

        OnBeforeDamage(ref amount, hitPoint);
        if (amount <= 0f)
        {
            return;
        }

        health -= amount;
        flashTimer = 0.12f;
        isAggro = true; // getting hit always gets the enemy's attention
        Debug.Log($"{name} took {amount:F1} damage ({Mathf.Max(health, 0f):F1}/{maxHealth} HP left).");
        Sfx.PlayAt(SfxLibrary.EnemyHit, transform.position + Vector3.up, 0.8f);

        // Knock back away from the player; harder (faster) hits launch further.
        Vector3 away = playerTransform != null
            ? transform.position - playerTransform.position
            : transform.position - hitPoint;
        away.y = 0f;
        if (away.sqrMagnitude > 0.001f)
        {
            away.Normalize();
        }
        if (amount >= minDamageToStagger)
        {
            knockbackVelocity = away * Mathf.Min(amount * knockbackPerDamage, maxKnockbackSpeed);
            staggerTimer = staggerTime;

            SetTelegraph(0f);
            OnStaggered();
            if (AgentReady)
            {
                agent.ResetPath();
            }
        }

        if (health <= 0f)
        {
            Die();
        }
    }

    private void UpdateStagger()
    {
        staggerTimer -= Time.deltaTime;
        agent.Move(knockbackVelocity * Time.deltaTime); // stays on the NavMesh
        knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, 40f * Time.deltaTime);
    }

    private void Die()
    {
        isDead = true;
        Debug.Log($"{name} destroyed.");
        Sfx.PlayAt(SfxLibrary.EnemyDeath, transform.position + Vector3.up, 1f);
        if (renderers.Length > 0)
        {
            // Burst of body-colored chunks.
            Fx.Debris(transform.position + Vector3.up, renderers[0].sharedMaterial, baseColors[0], 14, 7f, 0.25f);
        }
        AnyEnemyDied?.Invoke(this);
        OnDied();

        if (agent != null)
        {
            agent.enabled = false;
        }
        foreach (Collider c in GetComponentsInChildren<Collider>())
        {
            c.enabled = false;
        }

        StartCoroutine(DeathRoutine());
    }

    private IEnumerator DeathRoutine()
    {
        // Quick launch-and-shrink so kills read clearly even without effects.
        Vector3 startScale = transform.localScale;
        Vector3 launch = knockbackVelocity * 0.5f + Vector3.up * 4f;
        const float duration = 0.3f;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            transform.position += launch * Time.deltaTime;
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t / duration);
            yield return null;
        }

        Destroy(gameObject);
    }

    // ---------------- Visual feedback ----------------

    private void UpdateColors()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            Color color = flashTimer > 0f
                ? Color.white
                : Color.Lerp(baseColors[i], telegraphColor, telegraphAmount);

            renderers[i].GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor(BaseColorId, color);
            propertyBlock.SetColor(ColorId, color);
            renderers[i].SetPropertyBlock(propertyBlock);
        }
    }

    private static Color ReadBaseColor(Material material)
    {
        if (material == null) return Color.white;
        if (material.HasProperty(BaseColorId)) return material.GetColor(BaseColorId);
        if (material.HasProperty(ColorId)) return material.GetColor(ColorId);
        return Color.white;
    }
}
