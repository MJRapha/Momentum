// CameraLook.cs
//
// Simple first-person mouse look. Attach this to the Camera itself
// (child of the Player object). The player body yaw rotation is applied
// to "playerBody" so wall-run raycasts (which use transform.right/forward
// on the player) stay in sync with where the camera is facing.
//
// SETUP:
//   1. Attach to the Main Camera, which should be a child of "Player".
//   2. Drag the "Player" root object into the "playerBody" field.

using UnityEngine;

public class CameraLook : MonoBehaviour
{
    [SerializeField] private Transform playerBody;
    [SerializeField] private float mouseSensitivity = 2.5f;
    [SerializeField] private float minPitch = -85f;
    [SerializeField] private float maxPitch = 85f;

    private float pitch;
    private Camera cam;

    /// <summary>Camera roll in degrees (set by CameraEffects for wall-run tilt and shake).</summary>
    public float Roll { get; set; }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        cam = GetComponent<Camera>();
        ApplySettings();
        GameSettings.Changed += ApplySettings;
    }

    private void OnDestroy()
    {
        GameSettings.Changed -= ApplySettings;
    }

    // Field of view comes from the Settings menu.
    private void ApplySettings()
    {
        if (cam != null)
        {
            cam.fieldOfView = GameSettings.FieldOfView;
        }
    }

    private void Update()
    {
        if (PauseMenu.IsPaused)
        {
            return;
        }

        float sensitivity = mouseSensitivity * GameSettings.MouseSensitivity;
        float mouseX = Input.GetAxis("Mouse X") * sensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * sensitivity;

        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        transform.localRotation = Quaternion.Euler(pitch, 0f, Roll);

        if (playerBody != null)
        {
            playerBody.Rotate(Vector3.up * mouseX);
        }
    }
}
