// ViewModel.cs
//
// First-person arms, built from simple shapes (no models needed):
//   - Right: a glove that PUNCHES forward on every attack.
//   - Left: a grapple launcher that kicks back when the grapple fires and
//     stays raised while you're being pulled.
// Both bob while running, sway behind the mouse, pull back on a dash and
// tuck in during a wall-run.
//
// Added to the player camera automatically by PlayerFeedback.

using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Camera))]
public class ViewModel : MonoBehaviour
{
    [Header("Look")]
    [SerializeField] private Color sleeveColor = new Color(0.16f, 0.18f, 0.22f);
    [SerializeField] private Color gloveColor = new Color(0.2f, 0.8f, 0.3f);
    [SerializeField] private Color launcherColor = new Color(0.3f, 0.9f, 1f);

    [Header("Motion")]
    [SerializeField] private float punchDuration = 0.22f;
    [SerializeField] private float punchReach = 0.35f;
    [SerializeField] private float bobAmount = 0.02f;
    [SerializeField] private float swayAmount = 0.02f;

    private static readonly Vector3 RightRest = new Vector3(0.3f, -0.3f, 0.55f);
    private static readonly Vector3 LeftRest = new Vector3(-0.3f, -0.32f, 0.5f);
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    private PlayerMovementController movement;
    private MomentumMeleeAttack attack;
    private GrappleHookController grapple;

    private Transform rightArm;
    private Transform leftArm;

    private float punchTime = -1f; // < 0 = not punching
    private float grappleKick;
    private float dashPull;
    private float bobPhase;
    private Vector3 sway;

    private void Awake()
    {
        movement = GetComponentInParent<PlayerMovementController>();
        attack = GetComponentInParent<MomentumMeleeAttack>();
        grapple = GetComponentInParent<GrappleHookController>();

        // Arms sit very close to the camera; don't let them get clipped.
        GetComponent<Camera>().nearClipPlane = 0.05f;

        BuildArms();
    }

    private void OnEnable()
    {
        if (attack != null) attack.Swung += OnSwung;
        if (grapple != null) grapple.GrappleStarted += OnGrappleStarted;
        if (movement != null) movement.Dashed += OnDashed;
    }

    private void OnDisable()
    {
        if (attack != null) attack.Swung -= OnSwung;
        if (grapple != null) grapple.GrappleStarted -= OnGrappleStarted;
        if (movement != null) movement.Dashed -= OnDashed;
    }

    private void OnSwung(float damage) => punchTime = 0f;
    private void OnGrappleStarted(Vector3 point) => grappleKick = 1f;
    private void OnDashed() => dashPull = 1f;

    private void LateUpdate()
    {
        if (PauseMenu.IsPaused)
        {
            return;
        }

        float dt = Time.deltaTime;

        // Running bob (only on the ground).
        Vector3 bob = Vector3.zero;
        if (movement != null && movement.IsGrounded && !movement.IsSliding && movement.CurrentSpeed > 0.5f)
        {
            bobPhase += dt * movement.CurrentSpeed * 1.3f;
            float strength = Mathf.Min(movement.CurrentSpeed / 9f, 1.5f);
            bob = new Vector3(Mathf.Sin(bobPhase) * bobAmount, Mathf.Abs(Mathf.Cos(bobPhase)) * bobAmount, 0f) * strength;
        }

        // Arms lag slightly behind the mouse.
        Vector3 swayTarget = new Vector3(-Input.GetAxis("Mouse X"), -Input.GetAxis("Mouse Y"), 0f) * swayAmount;
        sway = Vector3.Lerp(sway, swayTarget, 1f - Mathf.Exp(-10f * dt));

        // Dash pulls both arms back; wall-running tucks them in and down.
        dashPull = Mathf.MoveTowards(dashPull, 0f, 4f * dt);
        Vector3 common = bob + sway + new Vector3(0f, -0.05f, -0.12f) * dashPull;
        if (movement != null && movement.IsWallRunning)
        {
            common += new Vector3(0f, -0.06f, -0.05f);
        }

        // Right glove: punch out and back.
        Vector3 punchOffset = Vector3.zero;
        Quaternion punchRotation = Quaternion.identity;
        if (punchTime >= 0f)
        {
            punchTime += dt / punchDuration;
            float t = Mathf.Clamp01(punchTime);
            float extend = Mathf.Sin(t * Mathf.PI); // 0 -> 1 -> 0
            punchOffset = new Vector3(-0.12f, 0.06f, punchReach) * extend;
            punchRotation = Quaternion.Euler(-10f * extend, -15f * extend, 0f);
            if (punchTime >= 1f)
            {
                punchTime = -1f;
            }
        }
        rightArm.localPosition = RightRest + common + punchOffset;
        rightArm.localRotation = punchRotation;

        // Left launcher: recoil on fire, raised while grappling.
        grappleKick = Mathf.MoveTowards(grappleKick, 0f, 5f * dt);
        bool grappling = grapple != null && grapple.IsGrappling;
        Vector3 leftOffset = new Vector3(0f, 0.04f, -0.12f) * grappleKick + (grappling ? new Vector3(0.04f, 0.08f, 0.05f) : Vector3.zero);
        leftArm.localPosition = Vector3.Lerp(leftArm.localPosition, LeftRest + common + leftOffset, 1f - Mathf.Exp(-20f * dt));
        leftArm.localRotation = Quaternion.Euler(-25f * grappleKick, 0f, 0f);
    }

    // ---------------- Building ----------------

    private void BuildArms()
    {
        rightArm = new GameObject("ViewModel_Right").transform;
        rightArm.SetParent(transform, false);
        rightArm.localPosition = RightRest;
        Part(rightArm, PrimitiveType.Capsule, new Vector3(0f, 0f, -0.02f), new Vector3(0.09f, 0.2f, 0.09f), Quaternion.Euler(90f, 0f, 0f), sleeveColor);
        Part(rightArm, PrimitiveType.Cube, new Vector3(0f, 0f, 0.22f), new Vector3(0.13f, 0.12f, 0.14f), Quaternion.identity, gloveColor);
        Part(rightArm, PrimitiveType.Cube, new Vector3(0f, 0.065f, 0.22f), new Vector3(0.11f, 0.02f, 0.1f), Quaternion.identity, launcherColor);

        leftArm = new GameObject("ViewModel_Left").transform;
        leftArm.SetParent(transform, false);
        leftArm.localPosition = LeftRest;
        Part(leftArm, PrimitiveType.Capsule, new Vector3(0f, 0f, -0.02f), new Vector3(0.09f, 0.2f, 0.09f), Quaternion.Euler(90f, 0f, 0f), sleeveColor);
        Part(leftArm, PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0.2f), new Vector3(0.08f, 0.1f, 0.08f), Quaternion.Euler(90f, 0f, 0f), sleeveColor);
        Part(leftArm, PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.31f), new Vector3(0.06f, 0.06f, 0.04f), Quaternion.identity, launcherColor);
    }

    private static void Part(Transform parent, PrimitiveType type, Vector3 localPosition, Vector3 scale, Quaternion rotation, Color color)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = type.ToString();
        DestroyImmediate(part.GetComponent<Collider>()); // purely visual
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localRotation = rotation;
        part.transform.localScale = scale;

        Renderer renderer = part.GetComponent<Renderer>();
        renderer.shadowCastingMode = ShadowCastingMode.Off; // floating arms shouldn't cast shadows
        renderer.receiveShadows = false;

        MaterialPropertyBlock block = new MaterialPropertyBlock();
        block.SetColor(BaseColorId, color);
        block.SetColor(ColorId, color);
        renderer.SetPropertyBlock(block);
    }
}
