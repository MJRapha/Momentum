// CameraEffects.cs
//
// Makes speed and impacts FEEL fast and heavy:
//   - Field of view widens as you go faster (on top of the FOV setting).
//   - The camera tilts away from the wall while wall-running.
//   - Screen shake: call CameraEffects.Shake(amount) from anywhere.
//
// Added to the player camera automatically by PlayerFeedback.

using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraEffects : MonoBehaviour
{
    [Header("Speed FOV")]
    [SerializeField] private float maxFovBoost = 12f;   // extra degrees at top speed
    [SerializeField] private float boostStartSpeed = 8f;
    [SerializeField] private float boostFullSpeed = 25f;

    [Header("Wall-run tilt")]
    [SerializeField] private float wallRunTilt = 8f;    // degrees; make negative to tilt the other way

    [Header("Crouch / slide")]
    [SerializeField] private float crouchCameraDrop = 0.7f; // meters the camera lowers while sliding

    [Header("Shake")]
    [SerializeField] private float maxShakeOffset = 0.25f;
    [SerializeField] private float maxShakeRoll = 3f;
    [SerializeField] private float shakeDecay = 1.8f;   // trauma lost per second

    private static CameraEffects instance;

    private Camera cam;
    private CameraLook look;
    private PlayerMovementController movement;
    private Vector3 basePosition;
    private float fovBoost;
    private float tilt;
    private float trauma;

    /// <summary>Adds screen shake (0.1 = light bump, 0.5 = big hit, 1 = maximum).</summary>
    public static void Shake(float amount)
    {
        if (instance != null)
        {
            instance.trauma = Mathf.Clamp01(instance.trauma + amount);
        }
    }

    private void Awake()
    {
        instance = this;
        cam = GetComponent<Camera>();
        look = GetComponent<CameraLook>();
        movement = GetComponentInParent<PlayerMovementController>();
        basePosition = transform.localPosition;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private void LateUpdate()
    {
        if (PauseMenu.IsPaused)
        {
            return;
        }

        float dt = Time.deltaTime;

        // Speed FOV
        float speed = movement != null ? movement.Velocity.magnitude : 0f;
        float targetBoost = Mathf.InverseLerp(boostStartSpeed, boostFullSpeed, speed) * maxFovBoost;
        fovBoost = Mathf.Lerp(fovBoost, targetBoost, 1f - Mathf.Exp(-6f * dt));
        cam.fieldOfView = GameSettings.FieldOfView + fovBoost;

        // Wall-run tilt (away from the wall)
        float targetTilt = movement != null ? movement.WallSide * wallRunTilt : 0f;
        tilt = Mathf.Lerp(tilt, targetTilt, 1f - Mathf.Exp(-8f * dt));

        // Shake (squared so small trauma is subtle and big trauma is punchy)
        trauma = Mathf.Max(0f, trauma - shakeDecay * dt);
        float shake = trauma * trauma;
        float crouch = movement != null ? movement.CrouchAmount : 0f;
        transform.localPosition = basePosition + Vector3.down * crouchCameraDrop * crouch
                                  + Random.insideUnitSphere * maxShakeOffset * shake;
        float shakeRoll = Random.Range(-1f, 1f) * maxShakeRoll * shake;

        if (look != null)
        {
            look.Roll = tilt + shakeRoll;
        }
    }
}
