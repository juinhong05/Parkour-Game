using UnityEngine;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class FirstPersonCamera : MonoBehaviour
{
    private const string SensitivityPrefsKey = "MouseSensitivity";

    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private PlayerParkour playerParkour;
    [SerializeField] private Transform targetRoot;

    [Header("View")]
    [SerializeField] private float standingEyeHeight = 1.62f;
    [SerializeField] private float crouchingEyeHeight = 1.18f;
    [SerializeField] private float eyeHeightSharpness = 18f;
    [SerializeField] private float minPitch = -78f;
    [SerializeField] private float maxPitch = 78f;
    [SerializeField] private bool lockCursorOnStart = true;

    [Header("Input")]
    [SerializeField] private float mouseSensitivity = 2.2f;

    [Header("Feel")]
    [SerializeField] private float normalFov = 66f;
    [SerializeField] private float sprintFov = 76f;
    [SerializeField] private float slideFov = 80f;
    [SerializeField] private float fovSharpness = 10f;
    [SerializeField] private float walkBobAmount = 0.035f;
    [SerializeField] private float sprintBobAmount = 0.065f;
    [SerializeField] private float bobFrequency = 11f;
    [SerializeField] private float landingShakeDuration = 0.18f;
    [SerializeField] private float landingShakeStrength = 0.11f;

    private Camera viewCamera;
    private float yaw;
    private float pitch;
    private float currentEyeHeight;
    private float bobTimer;
    private float shakeTimer;
    private float shakeStrength;

    public float MouseSensitivity
    {
        get => mouseSensitivity;
        set
        {
            mouseSensitivity = Mathf.Max(0.05f, value);
            PlayerPrefs.SetFloat(SensitivityPrefsKey, mouseSensitivity);
        }
    }

    private void Reset()
    {
        viewCamera = GetComponent<Camera>();
        playerMovement = FindAnyObjectByType<PlayerMovement>();
        targetRoot = playerMovement != null ? playerMovement.transform : null;
        playerParkour = playerMovement != null ? playerMovement.GetComponent<PlayerParkour>() : null;
    }

    private void Awake()
    {
        viewCamera = GetComponent<Camera>();
        mouseSensitivity = PlayerPrefs.GetFloat(SensitivityPrefsKey, mouseSensitivity);
        currentEyeHeight = standingEyeHeight;
    }

    private void Start()
    {
        if (playerMovement == null)
        {
            playerMovement = FindAnyObjectByType<PlayerMovement>();
        }

        if (targetRoot == null && playerMovement != null)
        {
            targetRoot = playerMovement.transform;
        }

        if (playerParkour == null && playerMovement != null)
        {
            playerParkour = playerMovement.GetComponent<PlayerParkour>();
        }

        if (targetRoot != null)
        {
            yaw = targetRoot.eulerAngles.y;
        }

        Vector3 euler = transform.eulerAngles;
        pitch = NormalizePitch(euler.x);

        if (playerMovement != null)
        {
            playerMovement.Landed += HandleLanding;
        }

        if (lockCursorOnStart)
        {
            bool menuOwnsCursor = GameManager.Instance != null && (GameManager.Instance.IsInMainMenu || GameManager.Instance.CourseIsComplete);
            SetCursorLocked(!menuOwnsCursor);
        }
    }

    private void OnDestroy()
    {
        if (playerMovement != null)
        {
            playerMovement.Landed -= HandleLanding;
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && (GameManager.Instance.IsInMainMenu || GameManager.Instance.CourseIsComplete))
        {
            SetCursorLocked(false);
            return;
        }

        if (Time.timeScale <= 0f || targetRoot == null)
        {
            return;
        }

        Vector2 lookDelta = ParkourInput.LookDelta;
        yaw += lookDelta.x * mouseSensitivity;
        pitch -= lookDelta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        if (playerParkour != null && playerParkour.IsPerformingParkour)
        {
            yaw = targetRoot.eulerAngles.y;
            return;
        }

        targetRoot.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    private void LateUpdate()
    {
        if (targetRoot == null)
        {
            return;
        }

        float targetEyeHeight = playerMovement != null && (playerMovement.IsCrouching || playerMovement.IsSliding)
            ? crouchingEyeHeight
            : standingEyeHeight;

        currentEyeHeight = Mathf.Lerp(currentEyeHeight, targetEyeHeight, 1f - Mathf.Exp(-eyeHeightSharpness * Time.deltaTime));
        Vector3 eyePosition = targetRoot.position + Vector3.up * currentEyeHeight;
        Vector3 bob = CalculateHeadBob();
        Vector3 shake = CalculateShakeOffset();
        Quaternion cameraRotation = Quaternion.Euler(pitch, yaw, 0f);

        transform.SetPositionAndRotation(eyePosition + bob + shake, cameraRotation);

        float targetFov = normalFov;
        if (playerMovement != null)
        {
            if (playerMovement.IsSliding)
            {
                targetFov = slideFov;
            }
            else if (playerMovement.IsSprinting)
            {
                targetFov = sprintFov;
            }
        }

        viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-fovSharpness * Time.deltaTime));
    }

    public void SetTarget(Transform newTarget, PlayerMovement movement)
    {
        if (playerMovement != null)
        {
            playerMovement.Landed -= HandleLanding;
        }

        targetRoot = newTarget;
        playerMovement = movement;
        playerParkour = movement != null ? movement.GetComponent<PlayerParkour>() : null;

        if (targetRoot != null)
        {
            yaw = targetRoot.eulerAngles.y;
        }

        if (playerMovement != null)
        {
            playerMovement.Landed += HandleLanding;
        }
    }

    public void SetCursorLocked(bool locked)
    {
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public void SnapToTargetRotation()
    {
        if (targetRoot == null)
        {
            return;
        }

        yaw = targetRoot.eulerAngles.y;
        pitch = 0f;
    }

    public void SnapToTargetPositionAndRotation()
    {
        if (targetRoot == null)
        {
            return;
        }

        SnapToTargetRotation();
        currentEyeHeight = playerMovement != null && (playerMovement.IsCrouching || playerMovement.IsSliding)
            ? crouchingEyeHeight
            : standingEyeHeight;
        bobTimer = 0f;
        shakeTimer = 0f;

        Vector3 eyePosition = targetRoot.position + Vector3.up * currentEyeHeight;
        transform.SetPositionAndRotation(eyePosition, Quaternion.Euler(pitch, yaw, 0f));
    }

    private Vector3 CalculateHeadBob()
    {
        if (playerMovement == null || !playerMovement.IsGrounded || !playerMovement.HasMoveInput || playerMovement.IsSliding)
        {
            bobTimer = Mathf.MoveTowards(bobTimer, 0f, Time.deltaTime * bobFrequency);
            return Vector3.zero;
        }

        float speed01 = Mathf.Clamp01(playerMovement.CurrentPlanarSpeed / 8.25f);
        bobTimer += Time.deltaTime * bobFrequency * Mathf.Lerp(0.55f, 1.35f, speed01);
        float amount = Mathf.Lerp(walkBobAmount, sprintBobAmount, speed01);
        return transform.up * (Mathf.Sin(bobTimer) * amount) + transform.right * (Mathf.Cos(bobTimer * 0.5f) * amount * 0.45f);
    }

    private Vector3 CalculateShakeOffset()
    {
        if (shakeTimer <= 0f)
        {
            return Vector3.zero;
        }

        shakeTimer -= Time.deltaTime;
        float normalized = Mathf.Clamp01(shakeTimer / landingShakeDuration);
        float strength = shakeStrength * normalized;
        return transform.right * Random.Range(-strength, strength) + transform.up * Random.Range(-strength, strength);
    }

    private void HandleLanding(float impactSpeed)
    {
        shakeTimer = landingShakeDuration;
        shakeStrength = landingShakeStrength * Mathf.Clamp(impactSpeed / 18f, 0.4f, 1.6f);
    }

    private static float NormalizePitch(float value)
    {
        if (value > 180f)
        {
            value -= 360f;
        }

        return value;
    }
}
