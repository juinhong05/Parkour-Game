using System;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[DisallowMultipleComponent]
public class PlayerMovement : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Transform groundCheck;
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerParkour parkour;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 2.5f;
    [SerializeField] private float runSpeed = 5.25f;
    [SerializeField] private float sprintSpeed = 8.25f;
    [SerializeField] private float crouchSpeed = 2.2f;
    [SerializeField] private float acceleration = 24f;
    [SerializeField] private float deceleration = 30f;
    [SerializeField] private float rotationSharpness = 16f;
    [SerializeField] private bool rotateTowardsMoveDirection = true;

    [Header("Jump And Gravity")]
    [SerializeField] private float jumpHeight = 1.55f;
    [SerializeField] private float gravity = -28f;
    [SerializeField] private float groundedStickForce = -4f;
    [SerializeField] private float terminalVelocity = -45f;
    [SerializeField] private float groundCheckRadius = 0.22f;
    [SerializeField] private LayerMask groundLayers = ~0;

    [Header("Crouch And Slide")]
    [SerializeField] private float crouchHeight = 1.15f;
    [SerializeField] private float crouchTransitionSpeed = 12f;
    [SerializeField] private float slideStartSpeed = 11f;
    [SerializeField] private float slideDuration = 0.75f;
    [SerializeField] private float slideControl = 0.35f;
    [SerializeField] private float standCheckRadius = 0.28f;
    [SerializeField] private LayerMask standBlockingLayers = ~0;

    [Header("Impulse")]
    [SerializeField] private float impulseDecay = 18f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
    private static readonly int GroundedHash = Animator.StringToHash("Grounded");
    private static readonly int SprintingHash = Animator.StringToHash("Sprinting");
    private static readonly int CrouchingHash = Animator.StringToHash("Crouching");
    private static readonly int SlidingHash = Animator.StringToHash("Sliding");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int LandHash = Animator.StringToHash("Land");

    private CharacterController controller;
    private MovingPlatform currentPlatform;
    private Vector3 horizontalVelocity;
    private Vector3 externalVelocity;
    private Vector3 slideDirection;
    private float verticalVelocity;
    private float slideTimer;
    private float originalHeight;
    private Vector3 originalCenter;
    private bool wasGrounded;
    private bool controlBlocked;
    private bool applyGravityWhileBlocked = true;

    public event Action Jumped;
    public event Action<float> Landed;
    public event Action SlideStarted;
    public event Action SlideEnded;

    public CharacterController Controller => controller;
    public Vector2 MoveInput { get; private set; }
    public Vector3 MoveDirectionWorld { get; private set; }
    public bool JumpPressedThisFrame { get; private set; }
    public bool CrouchPressedThisFrame { get; private set; }
    public bool CrouchHeld { get; private set; }
    public bool SprintHeld { get; private set; }
    public bool HasMoveInput => MoveInput.sqrMagnitude > 0.01f;
    public bool IsGrounded { get; private set; }
    public bool IsSprinting { get; private set; }
    public bool IsCrouching { get; private set; }
    public bool IsSliding { get; private set; }
    public bool ControlsBlocked => controlBlocked;
    public float VerticalVelocity => verticalVelocity;
    public float CurrentPlanarSpeed => new Vector3(controller.velocity.x, 0f, controller.velocity.z).magnitude;

    private void Reset()
    {
        cameraTransform = Camera.main != null ? Camera.main.transform : null;
        animator = GetComponentInChildren<Animator>();
        parkour = GetComponent<PlayerParkour>();
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        controller.detectCollisions = true;
        controller.skinWidth = Mathf.Min(controller.skinWidth, 0.04f);
        originalHeight = controller.height;
        originalCenter = controller.center;
    }

    private void Start()
    {
        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        if (parkour == null)
        {
            parkour = GetComponent<PlayerParkour>();
        }
    }

    private void Update()
    {
        CacheInput();
        UpdateGrounded();

        if (controlBlocked)
        {
            if (applyGravityWhileBlocked)
            {
                ApplyBlockedGravity();
            }

            UpdateAnimator();
            wasGrounded = IsGrounded;
            return;
        }

        bool parkourStarted = false;
        if (JumpPressedThisFrame && IsGrounded && parkour != null)
        {
            parkourStarted = parkour.TryBeginGroundParkour(MoveDirectionWorld);
        }

        if (parkourStarted)
        {
            UpdateAnimator();
            wasGrounded = IsGrounded;
            return;
        }

        HandleCrouchAndSlide();
        HandleJump();
        ApplyMovement();
        UpdateAnimator();
        wasGrounded = IsGrounded;
    }

    public void SetControlBlocked(bool blocked)
    {
        SetControlBlocked(blocked, true);
    }

    public void SetControlBlocked(bool blocked, bool applyGravity)
    {
        controlBlocked = blocked;
        applyGravityWhileBlocked = applyGravity;

        if (blocked)
        {
            horizontalVelocity = Vector3.zero;
            EndSlide(false);
        }
    }

    public void MoveCharacter(Vector3 motion)
    {
        controller.Move(motion);
    }

    public void SetVerticalVelocity(float value)
    {
        verticalVelocity = value;
    }

    public void ResetVerticalVelocity()
    {
        verticalVelocity = 0f;
    }

    public void AddImpulse(Vector3 impulse)
    {
        externalVelocity += impulse;
    }

    public void ResetVelocity()
    {
        horizontalVelocity = Vector3.zero;
        externalVelocity = Vector3.zero;
        verticalVelocity = groundedStickForce;
    }

    public void Teleport(Vector3 position, Quaternion rotation)
    {
        bool wasEnabled = controller.enabled;
        controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        controller.enabled = wasEnabled;
        ResetVelocity();
        EndSlide(false);
    }

    public void SetCurrentPlatform(MovingPlatform platform)
    {
        currentPlatform = platform;
    }

    public void SendAnimationTrigger(string triggerName)
    {
        if (animator == null || string.IsNullOrWhiteSpace(triggerName))
        {
            return;
        }

        animator.SetTrigger(triggerName);
    }

    private void CacheInput()
    {
        MoveInput = ParkourInput.Move;
        MoveDirectionWorld = CalculateCameraRelativeDirection(MoveInput);
        JumpPressedThisFrame = ParkourInput.JumpPressedThisFrame;
        CrouchPressedThisFrame = ParkourInput.CrouchPressedThisFrame;
        CrouchHeld = ParkourInput.CrouchHeld;
        SprintHeld = ParkourInput.SprintHeld;
    }

    private Vector3 CalculateCameraRelativeDirection(Vector2 input)
    {
        if (input.sqrMagnitude <= 0.0001f)
        {
            return Vector3.zero;
        }

        Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
        Vector3 right = cameraTransform != null ? cameraTransform.right : transform.right;
        forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
        right = Vector3.ProjectOnPlane(right, Vector3.up).normalized;
        return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
    }

    private void UpdateGrounded()
    {
        Vector3 checkPosition = groundCheck != null ? groundCheck.position : GetDefaultGroundCheckPosition();
        IsGrounded = Physics.CheckSphere(checkPosition, groundCheckRadius, groundLayers, QueryTriggerInteraction.Ignore);

        if (IsGrounded && !wasGrounded && verticalVelocity < -6f)
        {
            Landed?.Invoke(Mathf.Abs(verticalVelocity));
            if (animator != null)
            {
                animator.SetTrigger(LandHash);
            }
        }

        if (IsGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = groundedStickForce;
        }
    }

    private Vector3 GetDefaultGroundCheckPosition()
    {
        Vector3 center = transform.TransformPoint(controller.center);
        float lowerOffset = Mathf.Max(controller.height * 0.5f - controller.radius, 0.05f);
        return center + Vector3.down * lowerOffset;
    }

    private void HandleCrouchAndSlide()
    {
        if (CrouchPressedThisFrame && IsGrounded && IsSprinting && HasMoveInput)
        {
            BeginSlide();
            return;
        }

        if (IsSliding)
        {
            slideTimer -= Time.deltaTime;
            if (slideTimer <= 0f || !CrouchHeld)
            {
                EndSlide(true);
            }

            return;
        }

        if (CrouchHeld && IsGrounded)
        {
            SetCrouch(true);
        }
        else
        {
            TryStand();
        }
    }

    private void HandleJump()
    {
        if (!JumpPressedThisFrame || !IsGrounded || IsSliding)
        {
            return;
        }

        TryStand();
        verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
        Jumped?.Invoke();

        if (animator != null)
        {
            animator.SetTrigger(JumpHash);
        }
    }

    private void ApplyMovement()
    {
        float targetSpeed = GetTargetSpeed();
        Vector3 targetVelocity = MoveDirectionWorld * targetSpeed;

        if (IsSliding)
        {
            float normalizedTime = 1f - Mathf.Clamp01(slideTimer / slideDuration);
            float slideSpeed = Mathf.Lerp(slideStartSpeed, runSpeed, normalizedTime);
            Vector3 steeredDirection = Vector3.Slerp(slideDirection, MoveDirectionWorld.sqrMagnitude > 0.01f ? MoveDirectionWorld : slideDirection, slideControl * Time.deltaTime);
            slideDirection = steeredDirection.normalized;
            targetVelocity = slideDirection * slideSpeed;
        }

        float rate = HasMoveInput || IsSliding ? acceleration : deceleration;
        horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, targetVelocity, rate * Time.deltaTime);

        if (rotateTowardsMoveDirection && (HasMoveInput || IsSliding))
        {
            Vector3 lookDirection = IsSliding ? slideDirection : MoveDirectionWorld;
            RotateTowards(lookDirection);
        }

        verticalVelocity = Mathf.Max(verticalVelocity + gravity * Time.deltaTime, terminalVelocity);
        externalVelocity = Vector3.MoveTowards(externalVelocity, Vector3.zero, impulseDecay * Time.deltaTime);

        Vector3 motion = (horizontalVelocity + externalVelocity) * Time.deltaTime;
        motion += Vector3.up * verticalVelocity * Time.deltaTime;

        if (currentPlatform != null && IsGrounded)
        {
            motion += currentPlatform.DeltaPosition;
        }

        CollisionFlags flags = controller.Move(motion);
        if ((flags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
        {
            verticalVelocity = 0f;
        }
    }

    private float GetTargetSpeed()
    {
        IsSprinting = SprintHeld && HasMoveInput && !IsCrouching && !IsSliding;

        if (IsCrouching)
        {
            return crouchSpeed;
        }

        if (IsSprinting)
        {
            return sprintSpeed;
        }

        float inputStrength = MoveInput.magnitude;
        return inputStrength < 0.55f ? walkSpeed : runSpeed;
    }

    private void BeginSlide()
    {
        IsSliding = true;
        slideTimer = slideDuration;
        slideDirection = MoveDirectionWorld.sqrMagnitude > 0.01f ? MoveDirectionWorld : transform.forward;
        horizontalVelocity = slideDirection * slideStartSpeed;
        SetCrouch(true);
        SlideStarted?.Invoke();
    }

    private void EndSlide(bool tryStand)
    {
        if (!IsSliding)
        {
            return;
        }

        IsSliding = false;
        slideTimer = 0f;
        SlideEnded?.Invoke();

        if (tryStand)
        {
            TryStand();
        }
    }

    private void SetCrouch(bool crouching)
    {
        IsCrouching = crouching;
        float targetHeight = crouching ? crouchHeight : originalHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, crouchTransitionSpeed * Time.deltaTime);
        float centerY = originalCenter.y - (originalHeight - controller.height) * 0.5f;
        controller.center = new Vector3(originalCenter.x, centerY, originalCenter.z);
    }

    private void TryStand()
    {
        if (!IsCrouching && !IsSliding)
        {
            return;
        }

        if (!CanStand())
        {
            SetCrouch(true);
            return;
        }

        IsCrouching = false;
        controller.height = Mathf.Lerp(controller.height, originalHeight, crouchTransitionSpeed * Time.deltaTime);
        controller.center = Vector3.Lerp(controller.center, originalCenter, crouchTransitionSpeed * Time.deltaTime);
    }

    private bool CanStand()
    {
        Vector3 center = transform.TransformPoint(originalCenter);
        float halfHeight = Mathf.Max(originalHeight * 0.5f - standCheckRadius, standCheckRadius);
        Vector3 bottom = center + Vector3.down * halfHeight;
        Vector3 top = center + Vector3.up * halfHeight;
        return !Physics.CheckCapsule(bottom, top, standCheckRadius, standBlockingLayers, QueryTriggerInteraction.Ignore);
    }

    private void RotateTowards(Vector3 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
    }

    private void ApplyBlockedGravity()
    {
        if (!IsGrounded)
        {
            verticalVelocity = Mathf.Max(verticalVelocity + gravity * Time.deltaTime, terminalVelocity);
            controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
        }
    }

    private void UpdateAnimator()
    {
        if (animator == null)
        {
            return;
        }

        animator.SetFloat(SpeedHash, CurrentPlanarSpeed, 0.12f, Time.deltaTime);
        animator.SetFloat(VerticalSpeedHash, verticalVelocity, 0.08f, Time.deltaTime);
        animator.SetBool(GroundedHash, IsGrounded);
        animator.SetBool(SprintingHash, IsSprinting);
        animator.SetBool(CrouchingHash, IsCrouching);
        animator.SetBool(SlidingHash, IsSliding);
    }

    private void OnDrawGizmosSelected()
    {
        CharacterController characterController = GetComponent<CharacterController>();
        if (characterController == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Vector3 checkPosition = groundCheck != null ? groundCheck.position : transform.TransformPoint(characterController.center) + Vector3.down * Mathf.Max(characterController.height * 0.5f - characterController.radius, 0.05f);
        Gizmos.DrawWireSphere(checkPosition, groundCheckRadius);
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (hit.collider == null)
        {
            return;
        }

        FallRespawnSurface fallSurface = hit.collider.GetComponentInParent<FallRespawnSurface>();
        if (fallSurface != null)
        {
            fallSurface.RespawnPlayerFromSurface(this);
        }
    }
}
