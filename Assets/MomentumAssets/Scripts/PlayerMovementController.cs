// PlayerMovementController.cs
//
// Core movement for "Momentum". Handles running, jumping, double jumping,
// wall running, wall jumping, sliding, dashing and grapple pulls. Built on
// Unity's CharacterController (no Rigidbody needed).
//
// This script is the ONLY place that calls controller.Move(). Other
// movement sources (e.g. GrappleHookController) feed velocity into it, so
// speed from any source is preserved and shows up in CurrentSpeed/Velocity.
//
// Forgiveness helpers:
//   - Coyote time: you can still jump for a moment after running off a ledge.
//   - Jump buffer: pressing jump just before landing still jumps on landing.
//
// Momentum tools:
//   - Slide (C or Left Ctrl while moving on the ground): a speed boost, low
//     friction, faster downhill. Jumping out of a slide keeps the speed, so
//     slide -> jump -> land -> slide chains build momentum.
//   - Dash (Q): a quick burst in the direction you're moving (or looking).
//     One dash per air-time; refreshed on landing or wall-running.
//
// SETUP:
//   1. Create an empty GameObject named "Player".
//   2. Add a CharacterController component to it.
//   3. Add this script to the same GameObject.
//   4. Child the main Camera under "Player" and assign it to "playerCamera".
//   5. Create two Layers named "Ground" and "Wall", assign them to your
//      level geometry, and set them in the Inspector fields below.
//      (Momentum > Build Gray-Box Test Level does all of this for you.)
//
// INPUT (default Unity Input Manager):
//   WASD move, Space jump, Left Shift sprint, C / Left Ctrl slide, Q dash

using System;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovementController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerCamera;

    [Header("Ground Movement")]
    [SerializeField] private float moveSpeed = 7f;
    [SerializeField] private float sprintMultiplier = 1.4f;
    [SerializeField] private float acceleration = 12f;
    [SerializeField] private float airControlMultiplier = 0.5f;

    [Header("Jumping")]
    [SerializeField] private float jumpForce = 8f;
    [SerializeField] private float doubleJumpForce = 7f;
    [SerializeField] private float gravity = -25f;
    [SerializeField] private float groundCheckDistance = 0.2f;
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float coyoteTime = 0.12f;   // grace period to jump after leaving a ledge
    [SerializeField] private float jumpBufferTime = 0.12f; // a jump pressed this early before landing still counts

    [Header("Wall Run")]
    [SerializeField] private LayerMask wallLayer;
    [SerializeField] private float wallCheckDistance = 0.7f;
    [SerializeField] private float wallRunSpeed = 9f;          // minimum speed; faster entries keep their speed
    [SerializeField] private float wallRunGravity = -4f;
    [SerializeField] private float wallRunMaxDuration = 2.5f;
    [SerializeField] private float wallRunMaxUpSpeed = 1.5f;   // upward speed kept when grabbing a wall (stops "climbing")

    [Header("Wall Jump (jump to the other side, like MotorSlice)")]
    [SerializeField] private float wallJumpUpForce = 8.5f;
    [SerializeField] private float wallJumpSideForce = 8f;     // push away from the wall
    [SerializeField] private float wallJumpForwardForce = 4f;  // keeps you moving forward
    [SerializeField] private float wallJumpLockTime = 0.25f;   // no re-grab / air-steering right after the jump

    [Header("Slide")]
    [SerializeField] private KeyCode slideKey = KeyCode.C;
    [SerializeField] private KeyCode slideKeyAlt = KeyCode.LeftControl;
    [SerializeField] private float slideMinStartSpeed = 4f;   // need at least this much speed to start a slide
    [SerializeField] private float slideBoost = 4f;           // extra speed when a slide starts
    [SerializeField] private float slideBoostCooldown = 1.2f; // so slide-spamming can't stack boosts
    [SerializeField] private float slideFriction = 5f;        // speed lost per second while sliding on flat ground
    [SerializeField] private float slideSlopeAcceleration = 1f; // how strongly slopes speed you up
    [SerializeField] private float slideEndSpeed = 3f;        // slide stops below this speed
    [SerializeField] private float slideSteering = 1.5f;
    [SerializeField] private float crouchHeight = 1.1f;
    [SerializeField] private float crouchMoveMultiplier = 0.5f; // walking speed while stuck crouched under something

    [Header("Dash")]
    [SerializeField] private KeyCode dashKey = KeyCode.Q;
    [SerializeField] private float dashSpeed = 22f;     // minimum speed during a dash (faster speeds are kept)
    [SerializeField] private float dashDuration = 0.15f;
    [SerializeField] private float dashCooldown = 0.9f;

    private CharacterController controller;
    private GrappleHookController grapple;
    private Vector3 velocity;
    private Vector3 currentMoveDirection;

    private bool isGrounded;
    private bool wasGrounded;
    private bool hasDoubleJumped;
    private Vector3 groundNormal = Vector3.up;
    private float coyoteTimer;
    private float jumpBufferTimer;

    private bool isWallRunning;
    private float wallRunTimer;
    private float wallRunEntrySpeed;
    private Vector3 wallNormal;
    private Collider currentWallCollider;
    private Collider lastWallCollider; // the wall we just left; can't be re-grabbed until we land
    private float wallJumpLockTimer;

    private bool isSliding;
    private float slideBoostTimer;
    private float standingHeight;
    private float crouchBlend; // 0 = standing, 1 = fully crouched

    private bool isDashing;
    private float dashTimer;
    private float dashCooldownTimer;
    private bool airDashAvailable = true;
    private Vector3 dashVelocity;

    // Exposed so other scripts (e.g. the momentum attack) can read current speed.
    /// <summary>Horizontal speed (m/s), from any movement source including the grapple.</summary>
    public float CurrentSpeed { get; private set; }
    /// <summary>Full 3D velocity the player moved with this frame.</summary>
    public Vector3 Velocity => velocity;
    public bool IsWallRunning => isWallRunning;
    public bool IsGrounded => isGrounded;
    public bool IsSliding => isSliding;
    public bool IsDashing => isDashing;
    /// <summary>True when a dash can be used right now (for the HUD).</summary>
    public bool DashReady => dashCooldownTimer <= 0f && (isGrounded || airDashAvailable || isWallRunning);
    /// <summary>0 = standing, 1 = fully crouched/sliding (the camera lowers with it).</summary>
    public float CrouchAmount => crouchBlend;

    /// <summary>+1 = wall-running on a wall to the right, -1 = to the left, 0 = not wall-running.</summary>
    public int WallSide => !isWallRunning ? 0 : (Vector3.Dot(wallNormal, transform.right) < 0f ? 1 : -1);

    // Events for sound/visual feedback (see PlayerFeedback).
    public event Action Jumped;
    public event Action DoubleJumped;
    public event Action WallRunStarted;
    public event Action WallJumped;
    public event Action Launched;
    public event Action SlideStarted;
    public event Action Dashed;
    /// <summary>Fired on touching down; the value is the downward speed at impact (m/s).</summary>
    public event Action<float> Landed;

    private Vector3 BodyCenter => transform.position + controller.center;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        grapple = GetComponent<GrappleHookController>();
        standingHeight = controller.height;

        // Sound & visual feedback live in their own component; add it if missing.
        if (GetComponent<PlayerFeedback>() == null)
        {
            gameObject.AddComponent<PlayerFeedback>();
        }
    }

    private void Update()
    {
        if (PauseMenu.IsPaused)
        {
            return; // time is frozen; also ignore jump presses
        }

        float dt = Time.deltaTime;
        TickTimers(dt);

        if (Input.GetButtonDown("Jump"))
        {
            jumpBufferTimer = jumpBufferTime;
        }

        CheckGround();

        bool grappling = grapple != null && grapple.IsGrappling;
        if (grappling && Input.GetKeyDown(dashKey) && CanDash())
        {
            // Dashing cancels the grapple.
            grapple.StopGrapple();
            StartDash();
            grappling = false;
        }

        if (grappling)
        {
            HandleGrappleMovement();
        }
        else
        {
            if (!isDashing && Input.GetKeyDown(dashKey) && CanDash())
            {
                StartDash();
            }

            if (isDashing)
            {
                HandleDashMovement(dt);
            }
            else
            {
                HandleSlideInput();
                CheckWallRun();

                if (isWallRunning)
                {
                    HandleWallRunMovement();
                }
                else if (isSliding)
                {
                    HandleSlideMovement(dt);
                }
                else if (wallJumpLockTimer <= 0f)
                {
                    HandleGroundAndAirMovement();
                }
                // While the wall-jump lock is active we keep the launch velocity untouched.

                HandleJumpInput();
                ApplyGravity();
            }
        }

        UpdateCrouch(dt);
        controller.Move(velocity * dt);

        Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
        CurrentSpeed = horizontalVelocity.magnitude;
    }

    private void TickTimers(float dt)
    {
        if (wallJumpLockTimer > 0f) wallJumpLockTimer -= dt;
        if (jumpBufferTimer > 0f) jumpBufferTimer -= dt;
        if (dashCooldownTimer > 0f) dashCooldownTimer -= dt;
        if (slideBoostTimer > 0f) slideBoostTimer -= dt;
        if (!isGrounded && coyoteTimer > 0f) coyoteTimer -= dt;
    }

    /// <summary>
    /// Clears all motion state (used on respawn so the player doesn't keep
    /// falling speed or a grapple slingshot from before death).
    /// </summary>
    public void ResetMotion()
    {
        velocity = Vector3.zero;
        currentMoveDirection = Vector3.zero;
        CurrentSpeed = 0f;
        hasDoubleJumped = false;
        wallJumpLockTimer = 0f;
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        lastWallCollider = null;
        currentWallCollider = null;
        isDashing = false;
        dashCooldownTimer = 0f;
        airDashAvailable = true;
        isSliding = false;
        EndWallRun();
    }

    /// <summary>
    /// Sets the player's velocity outright (jump pads, explosions...). Cancels
    /// grapple, dash, slide and wall-run, and refreshes the double jump.
    /// </summary>
    public void Launch(Vector3 newVelocity)
    {
        if (grapple != null && grapple.IsGrappling)
        {
            grapple.StopGrapple();
        }
        EndWallRun();
        isDashing = false;
        isSliding = false;

        velocity = newVelocity;
        currentMoveDirection = new Vector3(newVelocity.x, 0f, newVelocity.z);
        hasDoubleJumped = false;
        airDashAvailable = true;
        coyoteTimer = 0f;
        wallJumpLockTimer = 0.2f; // keep the launch untouched for a moment
        Launched?.Invoke();
    }

    // ---------------- Ground ----------------

    private void CheckGround()
    {
        // Short sphere cast from just above the feet. The old ray was
        // height/2 + distance long from the feet, which counted the player as
        // grounded up to ~1 m in the air.
        float radius = controller.radius * 0.9f;
        Vector3 origin = transform.position + Vector3.up * (radius + 0.05f);
        bool hitGround = Physics.SphereCast(
            origin,
            radius,
            Vector3.down,
            out RaycastHit hit,
            groundCheckDistance + 0.05f,
            groundLayer,
            QueryTriggerInteraction.Ignore);

        // Moving upward (just jumped / launched) never counts as grounded.
        isGrounded = hitGround && velocity.y <= 0.1f;
        groundNormal = isGrounded ? hit.normal : Vector3.up;

        if (isGrounded && !wasGrounded)
        {
            Landed?.Invoke(Mathf.Max(0f, -velocity.y));
        }
        wasGrounded = isGrounded;

        if (isGrounded)
        {
            hasDoubleJumped = false;
            airDashAvailable = true;
            coyoteTimer = coyoteTime;
            lastWallCollider = null; // landing makes every wall grabbable again
            if (velocity.y < 0f)
            {
                velocity.y = -2f;
            }
        }
    }

    private Vector3 GetInputDirection()
    {
        float horizontalInput = Input.GetAxisRaw("Horizontal");
        float verticalInput = Input.GetAxisRaw("Vertical");
        Vector3 inputDirection = transform.right * horizontalInput + transform.forward * verticalInput;
        return Vector3.ClampMagnitude(inputDirection, 1f);
    }

    private void HandleGroundAndAirMovement()
    {
        Vector3 inputDirection = GetInputDirection();

        float targetSpeed = moveSpeed * (Input.GetKey(KeyCode.LeftShift) ? sprintMultiplier : 1f);
        if (crouchBlend > 0.5f)
        {
            targetSpeed *= crouchMoveMultiplier; // stuck crouched under something low
        }
        Vector3 targetVelocity = inputDirection * targetSpeed;

        float lerpFactor = acceleration * Time.deltaTime * (isGrounded ? 1f : airControlMultiplier);

        float currentSpeed = currentMoveDirection.magnitude;
        if (!isGrounded && currentSpeed > targetSpeed)
        {
            // Momentum preservation: in the air, faster-than-run speed (from a
            // grapple slingshot or wall jump) is kept. Input only steers it.
            if (inputDirection.sqrMagnitude > 0.01f)
            {
                Vector3 steered = Vector3.Lerp(currentMoveDirection, inputDirection.normalized * currentSpeed, lerpFactor);
                currentMoveDirection = steered.normalized * currentSpeed;
            }
        }
        else
        {
            // Grounded (acts as friction) or below run speed: normal acceleration.
            currentMoveDirection = Vector3.Lerp(currentMoveDirection, targetVelocity, lerpFactor);
        }

        velocity.x = currentMoveDirection.x;
        velocity.z = currentMoveDirection.z;
    }

    // ---------------- Jumping ----------------

    private void HandleJumpInput()
    {
        if (jumpBufferTimer <= 0f)
        {
            return;
        }

        bool pressedThisFrame = Input.GetButtonDown("Jump");

        if (isWallRunning)
        {
            WallJump();
            jumpBufferTimer = 0f;
            return;
        }

        // On the ground, or just walked off a ledge (coyote time).
        if (isGrounded || coyoteTimer > 0f)
        {
            velocity.y = jumpForce;
            coyoteTimer = 0f;
            jumpBufferTimer = 0f;
            isSliding = false; // jumping out of a slide keeps its speed
            Jumped?.Invoke();
            return;
        }

        // Double jump happens immediately on the press; if it's already used,
        // the press stays buffered and fires as a normal jump on landing.
        if (pressedThisFrame && !hasDoubleJumped)
        {
            velocity.y = doubleJumpForce;
            hasDoubleJumped = true;
            jumpBufferTimer = 0f;
            DoubleJumped?.Invoke();
        }
    }

    private void ApplyGravity()
    {
        // The light wall-run gravity only applies while sliding down; any
        // leftover upward speed fades out at normal gravity.
        float currentGravity = isWallRunning && velocity.y <= 0f ? wallRunGravity : gravity;
        velocity.y += currentGravity * Time.deltaTime;
    }

    // ---------------- Slide & crouch ----------------

    private bool SlideHeld => Input.GetKey(slideKey) || Input.GetKey(slideKeyAlt);

    private void HandleSlideInput()
    {
        if (!isSliding)
        {
            if (SlideHeld && isGrounded && CurrentSpeed >= slideMinStartSpeed)
            {
                StartSlide();
            }
            return;
        }

        // Releasing the key, leaving the ground or slowing down ends the slide.
        if (!SlideHeld || !isGrounded)
        {
            isSliding = false;
        }
    }

    private void StartSlide()
    {
        isSliding = true;

        Vector3 direction = new Vector3(velocity.x, 0f, velocity.z);
        direction = direction.sqrMagnitude > 0.01f ? direction.normalized : transform.forward;

        float speed = CurrentSpeed;
        if (slideBoostTimer <= 0f)
        {
            speed += slideBoost;
            slideBoostTimer = slideBoostCooldown;
        }

        velocity.x = direction.x * speed;
        velocity.z = direction.z * speed;
        currentMoveDirection = new Vector3(velocity.x, 0f, velocity.z);
        SlideStarted?.Invoke();
    }

    private void HandleSlideMovement(float dt)
    {
        Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);

        // Slopes: the ground normal leans downhill, so its horizontal part
        // points the way gravity would pull a sliding object.
        Vector3 downhill = new Vector3(groundNormal.x, 0f, groundNormal.z);
        horizontal += downhill * (-gravity) * slideSlopeAcceleration * dt;

        // Friction slows you down on flat ground.
        float speed = Mathf.Max(0f, horizontal.magnitude - slideFriction * dt);

        // A little steering.
        Vector3 direction = horizontal.sqrMagnitude > 0.0001f ? horizontal.normalized : transform.forward;
        Vector3 input = GetInputDirection();
        if (input.sqrMagnitude > 0.01f)
        {
            direction = Vector3.Slerp(direction, input.normalized, slideSteering * dt).normalized;
        }

        horizontal = direction * speed;
        velocity.x = horizontal.x;
        velocity.z = horizontal.z;
        currentMoveDirection = horizontal;

        if (speed < slideEndSpeed)
        {
            isSliding = false;
        }
    }

    // Lowers the collider (and camera, via CrouchAmount) while sliding, and
    // only stands back up when there's room overhead.
    private void UpdateCrouch(float dt)
    {
        bool wantCrouch = isSliding || (crouchBlend > 0.01f && !HasHeadroom());
        float target = wantCrouch ? 1f : 0f;
        crouchBlend = Mathf.MoveTowards(crouchBlend, target, 8f * dt);

        float height = Mathf.Lerp(standingHeight, crouchHeight, crouchBlend);
        controller.height = height;
        controller.center = new Vector3(0f, height * 0.5f, 0f);
    }

    private bool HasHeadroom()
    {
        float radius = controller.radius * 0.95f;
        Vector3 bottom = transform.position + Vector3.up * (radius + 0.05f);
        Vector3 top = transform.position + Vector3.up * (standingHeight - radius);
        return !Physics.CheckCapsule(bottom, top, radius, groundLayer | wallLayer, QueryTriggerInteraction.Ignore);
    }

    // ---------------- Dash ----------------

    private bool CanDash()
    {
        return dashCooldownTimer <= 0f && (isGrounded || airDashAvailable || isWallRunning);
    }

    private void StartDash()
    {
        Vector3 direction = GetInputDirection();
        if (direction.sqrMagnitude < 0.01f)
        {
            direction = transform.forward;
        }
        direction.y = 0f;
        direction.Normalize();

        float speed = Mathf.Max(dashSpeed, CurrentSpeed);
        dashVelocity = direction * speed;

        if (!isGrounded && !isWallRunning)
        {
            airDashAvailable = false;
        }

        EndWallRun();
        isSliding = false;
        isDashing = true;
        dashTimer = dashDuration;
        dashCooldownTimer = dashCooldown;
        Dashed?.Invoke();
    }

    private void HandleDashMovement(float dt)
    {
        // A short, flat burst: no gravity during the dash.
        velocity = dashVelocity;
        currentMoveDirection = dashVelocity;

        dashTimer -= dt;
        if (dashTimer <= 0f)
        {
            isDashing = false; // the speed carries on (kept in the air, slowed by ground friction)
        }
    }

    // ---------------- Grapple ----------------

    private void HandleGrappleMovement()
    {
        EndWallRun();
        isSliding = false;

        // Pull velocity replaces our own. Gravity is skipped so it can't build
        // up during the pull. When the grapple releases, 'velocity' still holds
        // the pull vector -> the player is slingshotted forward.
        velocity = grapple.GetPullVelocity(BodyCenter);
        currentMoveDirection = new Vector3(velocity.x, 0f, velocity.z);

        if (Input.GetButtonDown("Jump"))
        {
            // Jump out of the grapple, keeping horizontal momentum.
            grapple.StopGrapple();
            velocity.y = Mathf.Max(velocity.y, jumpForce);
            jumpBufferTimer = 0f;
            Jumped?.Invoke();
            hasDoubleJumped = false;
        }
    }

    // ---------------- Wall Run ----------------

    private void CheckWallRun()
    {
        if (isGrounded)
        {
            EndWallRun();
            return;
        }

        if (wallJumpLockTimer > 0f)
        {
            return; // just wall-jumped: don't grab a wall again yet
        }

        bool hasForwardInput = Input.GetAxisRaw("Vertical") > 0.1f;

        RaycastHit hit;
        bool foundWall = false;
        Vector3 origin = BodyCenter;

        if (Physics.Raycast(origin, transform.right, out hit, wallCheckDistance, wallLayer)
            && hit.collider != lastWallCollider)
        {
            foundWall = true;
        }
        else if (Physics.Raycast(origin, -transform.right, out hit, wallCheckDistance, wallLayer)
                 && hit.collider != lastWallCollider)
        {
            foundWall = true;
        }

        if (foundWall && hasForwardInput)
        {
            if (!isWallRunning)
            {
                StartWallRun();
            }

            currentWallCollider = hit.collider;
            wallNormal = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;

            wallRunTimer += Time.deltaTime;
            if (wallRunTimer >= wallRunMaxDuration)
            {
                lastWallCollider = currentWallCollider; // fall off, can't re-stick to the same wall
                EndWallRun();
            }
        }
        else if (isWallRunning)
        {
            EndWallRun();
        }
    }

    private void StartWallRun()
    {
        isWallRunning = true;
        WallRunStarted?.Invoke();
        wallRunTimer = 0f;
        wallRunEntrySpeed = Mathf.Max(wallRunSpeed, CurrentSpeed); // keep incoming momentum
        hasDoubleJumped = false; // grabbing a wall refreshes the double jump...
        airDashAvailable = true; // ...and the air dash
        if (velocity.y < 0f)
        {
            velocity.y = 0f; // "catch" the wall instead of sliding down fast
        }
        else
        {
            // Grabbing a wall in the middle of a jump must not carry the full
            // jump speed along the wall, or the player rises several meters.
            velocity.y = Mathf.Min(velocity.y, wallRunMaxUpSpeed);
        }
    }

    private void EndWallRun()
    {
        isWallRunning = false;
        wallRunTimer = 0f;
    }

    private void HandleWallRunMovement()
    {
        // Run along the wall surface rather than into it.
        Vector3 wallForward = Vector3.ProjectOnPlane(transform.forward, wallNormal);
        wallForward.y = 0f;
        if (wallForward.sqrMagnitude < 0.0001f)
        {
            wallForward = transform.forward;
        }
        wallForward.Normalize();

        velocity.x = wallForward.x * wallRunEntrySpeed;
        velocity.z = wallForward.z * wallRunEntrySpeed;
        currentMoveDirection = new Vector3(velocity.x, 0f, velocity.z);
    }

    private void WallJump()
    {
        // Push away from the wall (toward the other side) while keeping forward momentum.
        Vector3 push = wallNormal * wallJumpSideForce + transform.forward * wallJumpForwardForce;
        velocity = new Vector3(push.x, wallJumpUpForce, push.z);
        currentMoveDirection = new Vector3(velocity.x, 0f, velocity.z);

        lastWallCollider = currentWallCollider; // this wall can't be re-grabbed until we land
        wallJumpLockTimer = wallJumpLockTime;
        coyoteTimer = 0f;
        EndWallRun();
        WallJumped?.Invoke();
    }
}
