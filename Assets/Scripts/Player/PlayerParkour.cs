using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
[DisallowMultipleComponent]
public class PlayerParkour : MonoBehaviour
{
    public enum ParkourAction
    {
        Vault,
        Climb,
        WallRun,
        WallJump
    }

    [Header("References")]
    [SerializeField] private Animator animator;

    [Header("Vaulting")]
    [SerializeField] private LayerMask vaultObstacleLayers = ~0;
    [SerializeField] private LayerMask landingLayers = ~0;
    [SerializeField] private float vaultCheckDistance = 1.35f;
    [SerializeField] private float vaultHeadClearanceHeight = 1.55f;
    [SerializeField] private float vaultForwardDistance = 1.45f;
    [SerializeField] private float vaultDuration = 0.35f;
    [SerializeField] private float vaultArcHeight = 0.65f;

    [Header("Climbing And Mantling")]
    [SerializeField] private LayerMask climbableLayers = ~0;
    [SerializeField] private float mantleCheckDistance = 1.25f;
    [SerializeField] private float mantleMinHeight = 1.05f;
    [SerializeField] private float mantleMaxHeight = 2.35f;
    [SerializeField] private float mantleProbeForward = 0.55f;
    [SerializeField] private float mantleLandingForward = 0.7f;
    [SerializeField] private float mantleDuration = 0.62f;

    [Header("Wall Running")]
    [SerializeField] private LayerMask wallRunLayers = ~0;
    [SerializeField] private float wallCheckDistance = 0.8f;
    [SerializeField] private float wallRunSpeed = 8.2f;
    [SerializeField] private float wallRunDuration = 1.25f;
    [SerializeField] private float wallRunGravity = -4f;
    [SerializeField] private float wallStickForce = 3.5f;
    [SerializeField] private float wallJumpUpSpeed = 7.5f;
    [SerializeField] private float wallJumpAwayForce = 7f;
    [SerializeField] private float wallJumpForwardForce = 3f;
    [SerializeField] private float minForwardDotForWallRun = 0.25f;

    private static readonly int VaultHash = Animator.StringToHash("Vault");
    private static readonly int ClimbHash = Animator.StringToHash("Climb");
    private static readonly int WallRunningHash = Animator.StringToHash("WallRunning");
    private static readonly int WallJumpHash = Animator.StringToHash("WallJump");

    private PlayerMovement movement;
    private Coroutine actionRoutine;
    private RaycastHit currentWallHit;
    private Vector3 wallRunDirection;
    private float wallRunTimer;

    public event Action<ParkourAction> ActionStarted;
    public event Action<ParkourAction> ActionEnded;

    public bool IsPerformingParkour { get; private set; }
    public bool IsWallRunning { get; private set; }

    private void Reset()
    {
        animator = GetComponentInChildren<Animator>();
    }

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        if (IsWallRunning)
        {
            UpdateWallRun();
            return;
        }

        if (!IsPerformingParkour && movement.JumpPressedThisFrame && !movement.IsGrounded)
        {
            TryStartWallRun();
        }
    }

    public bool TryBeginGroundParkour(Vector3 desiredDirection)
    {
        if (IsPerformingParkour || IsWallRunning)
        {
            return false;
        }

        Vector3 direction = desiredDirection.sqrMagnitude > 0.01f ? desiredDirection.normalized : transform.forward;

        if (TryFindMantleTarget(direction, out Vector3 mantleTarget))
        {
            actionRoutine = StartCoroutine(MantleRoutine(mantleTarget, direction));
            return true;
        }

        if (TryFindVaultTarget(direction, out Vector3 vaultTarget))
        {
            actionRoutine = StartCoroutine(VaultRoutine(vaultTarget, direction));
            return true;
        }

        return false;
    }

    public void CancelCurrentAction()
    {
        if (actionRoutine != null)
        {
            StopCoroutine(actionRoutine);
            actionRoutine = null;
        }

        if (IsWallRunning)
        {
            EndWallRun();
        }

        IsPerformingParkour = false;
        movement.SetControlBlocked(false);
    }

    private bool TryFindVaultTarget(Vector3 direction, out Vector3 target)
    {
        target = Vector3.zero;
        Vector3 chestOrigin = transform.position + Vector3.up * 0.9f;

        if (!Physics.Raycast(chestOrigin, direction, out RaycastHit frontHit, vaultCheckDistance, vaultObstacleLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        Vector3 headOrigin = transform.position + Vector3.up * vaultHeadClearanceHeight;
        if (Physics.Raycast(headOrigin, direction, vaultCheckDistance, vaultObstacleLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        Vector3 probeStart = frontHit.point + direction * vaultForwardDistance + Vector3.up * 1.4f;
        if (!Physics.Raycast(probeStart, Vector3.down, out RaycastHit groundHit, 2.6f, landingLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        if (!IsCapsuleAreaClear(groundHit.point + Vector3.up * 0.05f))
        {
            return false;
        }

        target = groundHit.point + Vector3.up * 0.05f;
        return true;
    }

    private bool TryFindMantleTarget(Vector3 direction, out Vector3 target)
    {
        target = Vector3.zero;
        Vector3 chestOrigin = transform.position + Vector3.up * 1.05f;

        if (!Physics.Raycast(chestOrigin, direction, out RaycastHit frontHit, mantleCheckDistance, climbableLayers, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        Vector3 probeStart = frontHit.point + direction * mantleProbeForward + Vector3.up * mantleMaxHeight;
        int surfaceMask = climbableLayers.value | landingLayers.value;

        if (!Physics.Raycast(probeStart, Vector3.down, out RaycastHit topHit, mantleMaxHeight + 0.8f, surfaceMask, QueryTriggerInteraction.Ignore))
        {
            return false;
        }

        float heightDifference = topHit.point.y - transform.position.y;
        if (heightDifference < mantleMinHeight || heightDifference > mantleMaxHeight)
        {
            return false;
        }

        Vector3 landing = topHit.point + direction * mantleLandingForward + Vector3.up * 0.05f;
        if (!IsCapsuleAreaClear(landing))
        {
            return false;
        }

        target = landing;
        return true;
    }

    private bool IsCapsuleAreaClear(Vector3 feetPosition)
    {
        CharacterController controller = movement.Controller;
        float radius = Mathf.Max(controller.radius * 0.9f, 0.2f);
        float halfHeight = Mathf.Max(controller.height * 0.5f - radius, radius);
        Vector3 center = feetPosition + Vector3.up * controller.height * 0.5f;
        Vector3 bottom = center + Vector3.down * halfHeight;
        Vector3 top = center + Vector3.up * halfHeight;
        int blockingMask = vaultObstacleLayers.value | climbableLayers.value | wallRunLayers.value;
        return !Physics.CheckCapsule(bottom, top, radius, blockingMask, QueryTriggerInteraction.Ignore);
    }

    private IEnumerator VaultRoutine(Vector3 target, Vector3 direction)
    {
        BeginAction(ParkourAction.Vault);

        if (animator != null)
        {
            animator.SetTrigger(VaultHash);
        }

        Vector3 start = transform.position;
        Quaternion startRotation = transform.rotation;
        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        float elapsed = 0f;

        while (elapsed < vaultDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / vaultDuration);
            float eased = Smooth01(t);
            Vector3 arc = Vector3.up * (Mathf.Sin(eased * Mathf.PI) * vaultArcHeight);
            Vector3 nextPosition = Vector3.Lerp(start, target, eased) + arc;
            movement.MoveCharacter(nextPosition - transform.position);
            transform.rotation = Quaternion.Slerp(startRotation, targetRotation, eased);
            yield return null;
        }

        movement.MoveCharacter(target - transform.position);
        EndAction(ParkourAction.Vault);
    }

    private IEnumerator MantleRoutine(Vector3 target, Vector3 direction)
    {
        BeginAction(ParkourAction.Climb);

        if (animator != null)
        {
            animator.SetTrigger(ClimbHash);
        }

        Vector3 start = transform.position;
        Vector3 liftPoint = new Vector3(start.x, target.y, start.z);
        Quaternion startRotation = transform.rotation;
        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        float elapsed = 0f;

        while (elapsed < mantleDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / mantleDuration);
            float eased = Smooth01(t);
            Vector3 nextPosition = t < 0.55f
                ? Vector3.Lerp(start, liftPoint, Smooth01(t / 0.55f))
                : Vector3.Lerp(liftPoint, target, Smooth01((t - 0.55f) / 0.45f));

            movement.MoveCharacter(nextPosition - transform.position);
            transform.rotation = Quaternion.Slerp(startRotation, targetRotation, eased);
            yield return null;
        }

        movement.MoveCharacter(target - transform.position);
        EndAction(ParkourAction.Climb);
    }

    private void BeginAction(ParkourAction action)
    {
        IsPerformingParkour = true;
        movement.SetControlBlocked(true, false);
        movement.ResetVerticalVelocity();
        ActionStarted?.Invoke(action);
    }

    private void EndAction(ParkourAction action)
    {
        IsPerformingParkour = false;
        actionRoutine = null;
        movement.ResetVelocity();
        movement.SetControlBlocked(false);
        ActionEnded?.Invoke(action);
    }

    private bool TryStartWallRun()
    {
        if (!movement.HasMoveInput)
        {
            return false;
        }

        bool foundLeft = Physics.Raycast(GetWallCheckOrigin(), -transform.right, out RaycastHit leftHit, wallCheckDistance, wallRunLayers, QueryTriggerInteraction.Ignore);
        bool foundRight = Physics.Raycast(GetWallCheckOrigin(), transform.right, out RaycastHit rightHit, wallCheckDistance, wallRunLayers, QueryTriggerInteraction.Ignore);

        if (!foundLeft && !foundRight)
        {
            return false;
        }

        currentWallHit = foundLeft && (!foundRight || leftHit.distance <= rightHit.distance) ? leftHit : rightHit;
        wallRunDirection = Vector3.Cross(Vector3.up, currentWallHit.normal).normalized;
        if (Vector3.Dot(wallRunDirection, transform.forward) < 0f)
        {
            wallRunDirection = -wallRunDirection;
        }

        if (Vector3.Dot(wallRunDirection, movement.MoveDirectionWorld.normalized) < minForwardDotForWallRun)
        {
            return false;
        }

        IsWallRunning = true;
        IsPerformingParkour = true;
        wallRunTimer = wallRunDuration;
        movement.SetControlBlocked(true, false);
        movement.ResetVerticalVelocity();

        if (animator != null)
        {
            animator.SetBool(WallRunningHash, true);
        }

        ActionStarted?.Invoke(ParkourAction.WallRun);
        return true;
    }

    private void UpdateWallRun()
    {
        wallRunTimer -= Time.deltaTime;

        if (movement.IsGrounded || wallRunTimer <= 0f || !RefreshWallHit())
        {
            EndWallRun();
            return;
        }

        if (movement.JumpPressedThisFrame)
        {
            WallJump();
            return;
        }

        Vector3 stickToWall = -currentWallHit.normal * wallStickForce;
        Vector3 wallGravity = Vector3.up * wallRunGravity;
        Vector3 motion = (wallRunDirection * wallRunSpeed + stickToWall + wallGravity) * Time.deltaTime;
        movement.MoveCharacter(motion);

        Quaternion targetRotation = Quaternion.LookRotation(wallRunDirection, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-12f * Time.deltaTime));
    }

    private bool RefreshWallHit()
    {
        Vector3 origin = GetWallCheckOrigin();
        bool found = Physics.Raycast(origin, -currentWallHit.normal, out RaycastHit hit, wallCheckDistance + 0.2f, wallRunLayers, QueryTriggerInteraction.Ignore);
        if (found)
        {
            currentWallHit = hit;
        }

        return found;
    }

    private void WallJump()
    {
        Vector3 jumpImpulse = currentWallHit.normal * wallJumpAwayForce + wallRunDirection * wallJumpForwardForce;
        EndWallRun();
        movement.SetVerticalVelocity(wallJumpUpSpeed);
        movement.AddImpulse(jumpImpulse);

        if (animator != null)
        {
            animator.SetTrigger(WallJumpHash);
        }

        ActionStarted?.Invoke(ParkourAction.WallJump);
        ActionEnded?.Invoke(ParkourAction.WallJump);
    }

    private void EndWallRun()
    {
        if (!IsWallRunning)
        {
            return;
        }

        IsWallRunning = false;
        IsPerformingParkour = false;
        movement.SetControlBlocked(false);

        if (animator != null)
        {
            animator.SetBool(WallRunningHash, false);
        }

        ActionEnded?.Invoke(ParkourAction.WallRun);
    }

    private Vector3 GetWallCheckOrigin()
    {
        return transform.position + Vector3.up * 1.1f;
    }

    private static float Smooth01(float value)
    {
        return value * value * (3f - 2f * value);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + Vector3.up * 1.05f;
        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(origin, origin + transform.forward * mantleCheckDistance);
        Gizmos.color = Color.magenta;
        Vector3 wallOrigin = transform.position + Vector3.up * 1.1f;
        Gizmos.DrawLine(wallOrigin, wallOrigin + transform.right * wallCheckDistance);
        Gizmos.DrawLine(wallOrigin, wallOrigin - transform.right * wallCheckDistance);
    }
}
