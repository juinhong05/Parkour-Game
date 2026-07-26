using UnityEngine;

[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class ThirdPersonCamera : MonoBehaviour
{
    private const string SensitivityPrefsKey = "MouseSensitivity";

    [Header("Follow")]
    [SerializeField] private Transform target;
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.55f, 0f);
    [SerializeField] private float distance = 5f;
    [SerializeField] private float minDistance = 1.1f;
    [SerializeField] private float followSharpness = 18f;

    [Header("Rotation")]
    [SerializeField] private float mouseSensitivity = 2.2f;
    [SerializeField] private float minPitch = -35f;
    [SerializeField] private float maxPitch = 72f;
    [SerializeField] private bool lockCursorOnStart = true;

    [Header("Collision")]
    [SerializeField] private LayerMask collisionLayers = ~0;
    [SerializeField] private float collisionRadius = 0.28f;
    [SerializeField] private float collisionOffset = 0.18f;

    [Header("Feel")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private float normalFov = 60f;
    [SerializeField] private float sprintFov = 68f;
    [SerializeField] private float fovSharpness = 10f;
    [SerializeField] private float landingShakeDuration = 0.18f;
    [SerializeField] private float landingShakeStrength = 0.12f;

    private Camera followCamera;
    private Vector3 currentPosition;
    private float yaw;
    private float pitch;
    private float currentDistance;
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
        followCamera = GetComponent<Camera>();
        normalFov = followCamera != null ? followCamera.fieldOfView : 60f;
    }

    private void Awake()
    {
        followCamera = GetComponent<Camera>();
        currentDistance = distance;
        mouseSensitivity = PlayerPrefs.GetFloat(SensitivityPrefsKey, mouseSensitivity);
    }

    private void Start()
    {
        if (target != null)
        {
            Vector3 euler = transform.eulerAngles;
            yaw = euler.y;
            pitch = euler.x;
            currentPosition = transform.position;
        }

        if (playerMovement != null)
        {
            playerMovement.Landed += HandleLanding;
        }

        if (lockCursorOnStart)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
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
        if (Time.timeScale <= 0f)
        {
            return;
        }

        Vector2 lookDelta = ParkourInput.LookDelta;
        yaw += lookDelta.x * mouseSensitivity;
        pitch -= lookDelta.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 targetPoint = target.position + targetOffset;
        Vector3 desiredDirection = rotation * Vector3.back;
        float desiredDistance = ResolveCameraDistance(targetPoint, desiredDirection);
        currentDistance = Mathf.Lerp(currentDistance, desiredDistance, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));

        Vector3 shake = CalculateShakeOffset();
        Vector3 desiredPosition = targetPoint + desiredDirection * currentDistance + shake;
        currentPosition = Vector3.Lerp(currentPosition, desiredPosition, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
        transform.SetPositionAndRotation(currentPosition, rotation);

        float targetFov = playerMovement != null && playerMovement.IsSprinting ? sprintFov : normalFov;
        followCamera.fieldOfView = Mathf.Lerp(followCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-fovSharpness * Time.deltaTime));
    }

    public void SetTarget(Transform newTarget, PlayerMovement movement)
    {
        if (playerMovement != null)
        {
            playerMovement.Landed -= HandleLanding;
        }

        target = newTarget;
        playerMovement = movement;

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

    private float ResolveCameraDistance(Vector3 targetPoint, Vector3 desiredDirection)
    {
        if (Physics.SphereCast(targetPoint, collisionRadius, desiredDirection, out RaycastHit hit, distance, collisionLayers, QueryTriggerInteraction.Ignore))
        {
            return Mathf.Clamp(hit.distance - collisionOffset, minDistance, distance);
        }

        return distance;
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
}
