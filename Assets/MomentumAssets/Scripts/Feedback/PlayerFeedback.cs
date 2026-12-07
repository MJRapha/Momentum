// PlayerFeedback.cs
//
// Turns the player's actions into sound and visual feedback, in one place:
//   - jump / double jump / wall-run / wall jump / landing / jump pad sounds
//   - grapple fire & release
//   - attack swing (pitch rises with speed), hit sounds, damage numbers,
//     sparks, screen shake, and hit-stop on heavy hits
//   - hurt / death / respawn / checkpoint / level complete sounds
//   - a wind loop that gets louder the faster you move
//
// Added automatically by PlayerMovementController, and it adds
// CameraEffects and ViewModel (first-person arms) to the player camera, so
// no scene setup is needed.

using UnityEngine;

[RequireComponent(typeof(PlayerMovementController))]
public class PlayerFeedback : MonoBehaviour
{
    [SerializeField] private float heavyHitDamage = 40f;   // at or above this a hit counts as "heavy"
    [SerializeField] private float windStartSpeed = 9f;
    [SerializeField] private float windFullSpeed = 28f;
    [SerializeField] private float windMaxVolume = 0.55f;

    private PlayerMovementController movement;
    private GrappleHookController grapple;
    private MomentumMeleeAttack attack;
    private PlayerHealth health;
    private LevelManager level;
    private AudioSource wind;
    private float lastHealth = -1f;

    private void Awake()
    {
        movement = GetComponent<PlayerMovementController>();
        grapple = GetComponent<GrappleHookController>();
        attack = GetComponent<MomentumMeleeAttack>();
        health = GetComponent<PlayerHealth>();

        CameraLook look = GetComponentInChildren<CameraLook>();
        if (look != null && look.GetComponent<CameraEffects>() == null)
        {
            look.gameObject.AddComponent<CameraEffects>();
        }
        if (look != null && look.GetComponent<ViewModel>() == null)
        {
            look.gameObject.AddComponent<ViewModel>(); // first-person arms
        }

        wind = gameObject.AddComponent<AudioSource>();
        wind.clip = SfxLibrary.WindLoop;
        wind.loop = true;
        wind.playOnAwake = false;
        wind.spatialBlend = 0f;
        wind.volume = 0f;
        wind.Play();
    }

    private void OnEnable()
    {
        movement.Jumped += OnJumped;
        movement.DoubleJumped += OnDoubleJumped;
        movement.WallRunStarted += OnWallRunStarted;
        movement.WallJumped += OnWallJumped;
        movement.Landed += OnLanded;
        movement.Launched += OnLaunched;
        movement.SlideStarted += OnSlideStarted;
        movement.Dashed += OnDashed;

        if (grapple != null)
        {
            grapple.GrappleStarted += OnGrappleStarted;
            grapple.GrappleEnded += OnGrappleEnded;
        }
        if (attack != null)
        {
            attack.Swung += OnSwung;
            attack.HitLanded += OnHitLanded;
            attack.HitBlocked += OnHitBlocked;
        }
        if (health != null)
        {
            health.HealthChanged += OnHealthChanged;
            health.Died += OnDied;
            health.Respawned += OnRespawned;
            health.CheckpointReached += OnCheckpointReached;
        }
    }

    private void OnDisable()
    {
        movement.Jumped -= OnJumped;
        movement.DoubleJumped -= OnDoubleJumped;
        movement.WallRunStarted -= OnWallRunStarted;
        movement.WallJumped -= OnWallJumped;
        movement.Landed -= OnLanded;
        movement.Launched -= OnLaunched;
        movement.SlideStarted -= OnSlideStarted;
        movement.Dashed -= OnDashed;

        if (grapple != null)
        {
            grapple.GrappleStarted -= OnGrappleStarted;
            grapple.GrappleEnded -= OnGrappleEnded;
        }
        if (attack != null)
        {
            attack.Swung -= OnSwung;
            attack.HitLanded -= OnHitLanded;
            attack.HitBlocked -= OnHitBlocked;
        }
        if (health != null)
        {
            health.HealthChanged -= OnHealthChanged;
            health.Died -= OnDied;
            health.Respawned -= OnRespawned;
            health.CheckpointReached -= OnCheckpointReached;
        }
    }

    private void Start()
    {
        level = LevelManager.Instance;
        if (level != null)
        {
            level.LevelCompleted += OnLevelCompleted;
        }
    }

    private void OnDestroy()
    {
        if (level != null)
        {
            level.LevelCompleted -= OnLevelCompleted;
        }
    }

    private void Update()
    {
        // Wind gets louder and higher-pitched with speed.
        float speed = movement.Velocity.magnitude;
        float amount = Mathf.InverseLerp(windStartSpeed, windFullSpeed, speed);
        wind.volume = Mathf.MoveTowards(wind.volume, amount * windMaxVolume, 1.5f * Time.deltaTime);
        wind.pitch = 0.8f + 0.6f * amount;
    }

    // ---------------- Movement ----------------

    private void OnJumped() => Sfx.Play(SfxLibrary.Jump, 0.55f);
    private void OnDoubleJumped() => Sfx.Play(SfxLibrary.DoubleJump, 0.55f);
    private void OnWallRunStarted() => Sfx.Play(SfxLibrary.WallRun, 0.5f);

    private void OnWallJumped()
    {
        Sfx.Play(SfxLibrary.WallJump, 0.6f);
        CameraEffects.Shake(0.1f);
    }

    private void OnLaunched()
    {
        Sfx.Play(SfxLibrary.Launch, 0.7f);
        CameraEffects.Shake(0.25f);
    }

    private void OnSlideStarted() => Sfx.Play(SfxLibrary.Slide, 0.6f);

    private void OnDashed()
    {
        Sfx.Play(SfxLibrary.Dash, 0.7f);
        CameraEffects.Shake(0.12f);
    }

    private void OnLanded(float fallSpeed)
    {
        if (fallSpeed < 4f)
        {
            return; // tiny drops (and spawning) stay silent
        }

        float impact = Mathf.InverseLerp(4f, 25f, fallSpeed);
        Sfx.Play(SfxLibrary.Land, 0.3f + 0.7f * impact);
        if (fallSpeed > 14f)
        {
            CameraEffects.Shake(0.15f + 0.3f * impact);
        }
    }

    // ---------------- Grapple ----------------

    private void OnGrappleStarted(Vector3 point) => Sfx.Play(SfxLibrary.GrappleFire, 0.6f);
    private void OnGrappleEnded() => Sfx.Play(SfxLibrary.GrappleRelease, 0.4f);

    // ---------------- Combat ----------------

    private void OnSwung(float damage)
    {
        // Faster swings sound sharper.
        float pitch = 0.85f + 0.5f * Mathf.InverseLerp(10f, 60f, damage);
        Sfx.Play(SfxLibrary.Swing, 0.5f, pitch);
    }

    private void OnHitLanded(float damage, Vector3 point)
    {
        bool heavy = damage >= heavyHitDamage;

        Sfx.Play(heavy ? SfxLibrary.HitHeavy : SfxLibrary.HitLight, heavy ? 1f : 0.8f);
        Fx.DamageNumber(point, damage);
        Fx.Debris(point, null, heavy ? new Color(1f, 0.6f, 0.2f) : Color.white,
            heavy ? 10 : 5, heavy ? 9f : 5f, 0.12f, 0.4f);
        CameraEffects.Shake(heavy ? 0.45f : 0.15f);

        if (heavy)
        {
            Fx.HitStop(0.07f);
        }
    }

    // The shield plays its own clang and "BLOCKED"; the player just feels the jolt.
    private void OnHitBlocked(Vector3 point) => CameraEffects.Shake(0.2f);

    // ---------------- Health & progress ----------------

    private void OnHealthChanged(float current, float max)
    {
        if (lastHealth >= 0f && current < lastHealth && current > 0f)
        {
            Sfx.Play(SfxLibrary.PlayerHurt, 0.7f);
            CameraEffects.Shake(0.35f);
        }
        lastHealth = current;
    }

    private void OnDied()
    {
        Sfx.Play(SfxLibrary.PlayerDeath, 0.8f, 1f, 0f);
        CameraEffects.Shake(0.6f);
    }

    private void OnRespawned() => Sfx.Play(SfxLibrary.Respawn, 0.6f, 1f, 0f);
    private void OnCheckpointReached() => Sfx.Play(SfxLibrary.Checkpoint, 0.6f, 1f, 0f);
    private void OnLevelCompleted(float time, float best, bool isNewBest) => Sfx.Play(SfxLibrary.LevelComplete, 0.8f, 1f, 0f);
}
