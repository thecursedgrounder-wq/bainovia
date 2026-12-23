using UnityEngine;

/// <summary>
/// Camera Controller - Fixed-angle isometric follow camera (Albion / League style).
/// Tracks the player from a high angled view; Alt + right-drag orbits for scouting,
/// mouse wheel zooms, Space returns to the home angle/zoom. Cursor stays visible so
/// the player can right-click to move and aim runes.
/// </summary>
public class CameraController : MonoBehaviour
{
    [Header("Follow Settings")]
    public Transform playerBody;
    public float followSmooth = 8f;
    public Vector3 positionOffset = new Vector3(0f, 1.2f, 0f);

    [Header("View Settings")]
    // Angled third-person view: distance 15.5 keeps the werebear and enemies
    // large enough to read their silhouettes while still showing the camp and
    // combat around them. Pitch 46 keeps the crag skyline in frame.
    public float defaultDistance = 15.5f;
    public float defaultPitch = 46f;
    public float defaultYaw = 0f;
    public float minDistance = 8f;
    public float maxDistance = 28f;
    public float zoomSpeed = 3f;
    public float orbitSpeed = 3f;
    public float fieldOfView = 45f;
    public bool invertY = false;

    [Header("Combat Camera")]
    public float combatShakeIntensity = 0.4f;
    public float combatShakeDuration = 0.25f;

    private Camera mainCamera;
    private float pitch;
    private float yaw;
    private float distance;
    private float shakeTimer;
    private bool orbitActive;
    private bool cameraLocked;

    void Start()
    {
        mainCamera = GetComponent<Camera>();
        if (mainCamera == null)
            mainCamera = Camera.main;

        if (playerBody == null)
        {
            var player = FindObjectOfType<BainoviaCharacterController>();
            if (player != null)
                playerBody = player.transform;
        }

        pitch = defaultPitch;
        yaw = defaultYaw;
        distance = defaultDistance;

        if (mainCamera != null)
            mainCamera.fieldOfView = fieldOfView;

        // Mouse-driven gameplay needs a free, visible cursor.
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ApplyTransforms(true);
    }

    void LateUpdate()
    {
        // Space locks the camera to the player (League-style). Holding Space
        // keeps the camera centred on the player; releasing it frees the camera.
        cameraLocked = Input.GetKey(KeyCode.Space);
        if (!cameraLocked)
            HandleOrbitZoom();
        ApplyTransforms(false);
        HandleCameraShake();
    }

    void HandleOrbitZoom()
    {
        if (GameMenuUI.IsOpen || GameScreensUI.IsBlocking) return;

        float wheel = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(wheel) > 0.001f)
        {
            distance = Mathf.Clamp(distance - wheel * zoomSpeed * 4f, minDistance, maxDistance);
        }

        bool orbitHeld = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        if (orbitHeld && Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X") * orbitSpeed;
            float pitchDir = invertY ? 1f : -1f;
            pitch = Mathf.Clamp(pitch + pitchDir * Input.GetAxis("Mouse Y") * orbitSpeed, 8f, 70f);
            orbitActive = true;
        }
        else if (orbitActive)
        {
            // Decay back to the home angle once the player releases the orbit.
            yaw = Mathf.Lerp(yaw, defaultYaw, Time.deltaTime * 4f);
            pitch = Mathf.Lerp(pitch, defaultPitch, Time.deltaTime * 4f);

            if (Mathf.Abs(yaw - defaultYaw) < 0.05f && Mathf.Abs(pitch - defaultPitch) < 0.05f)
            {
                yaw = defaultYaw;
                pitch = defaultPitch;
                orbitActive = false;
            }
        }

        // Home re-centers the view (Tab now opens the journal menu; Space is dodge).
        if (Input.GetKeyDown(KeyCode.Home))
        {
            distance = defaultDistance;
            yaw = defaultYaw;
            pitch = defaultPitch;
            orbitActive = false;
        }
    }

    void ApplyTransforms(bool snap)
    {
        if (playerBody == null)
            return;

        if (cameraLocked)
        {
            // Locked: camera sits behind and above the player, following tightly.
            Quaternion rotation = Quaternion.Euler(defaultPitch, defaultYaw, 0f);
            Vector3 targetPosition = playerBody.position + positionOffset + rotation * (Vector3.back * defaultDistance);
            transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * followSmooth * 2f);
            transform.rotation = rotation;
            return;
        }

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 targetPos = playerBody.position + positionOffset + rot * (Vector3.back * distance);

        if (snap)
        {
            transform.position = targetPos;
        }
        else
        {
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSmooth);
        }

        transform.rotation = rot;
    }

    void HandleCameraShake()
    {
        if (shakeTimer <= 0)
            return;

        shakeTimer -= Time.deltaTime;

        if (shakeTimer > 0)
        {
            Vector3 shakeOffset = Random.insideUnitSphere * combatShakeIntensity * Time.deltaTime * 10f;
            shakeOffset.y *= 0.5f;
            transform.position += shakeOffset;
        }
        else
        {
            shakeTimer = 0f;
        }
    }

    public void TriggerCombatShake()
    {
        shakeTimer = combatShakeDuration;
    }

    public void SetSensitivity(float sensitivity)
    {
        orbitSpeed = Mathf.Clamp(sensitivity / 80f, 0.5f, 6f);
    }
}