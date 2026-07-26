using UnityEngine;

[DisallowMultipleComponent]
public class PlayerAudio : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerParkour parkour;
    [SerializeField] private AudioSource audioSource;

    [Header("Footsteps")]
    [SerializeField] private AudioClip[] walkFootsteps;
    [SerializeField] private AudioClip[] runFootsteps;
    [SerializeField] private AudioClip[] sprintFootsteps;
    [SerializeField] private float walkStepInterval = 0.5f;
    [SerializeField] private float runStepInterval = 0.34f;
    [SerializeField] private float sprintStepInterval = 0.24f;

    [Header("Actions")]
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip landingClip;
    [SerializeField] private AudioClip slideClip;
    [SerializeField] private AudioClip vaultClip;
    [SerializeField] private AudioClip climbClip;
    [SerializeField] private AudioClip wallRunClip;
    [SerializeField] private AudioClip wallJumpClip;

    private float stepTimer;

    private void Reset()
    {
        movement = GetComponent<PlayerMovement>();
        parkour = GetComponent<PlayerParkour>();
        audioSource = GetComponent<AudioSource>();
    }

    private void Awake()
    {
        if (movement == null)
        {
            movement = GetComponent<PlayerMovement>();
        }

        if (parkour == null)
        {
            parkour = GetComponent<PlayerParkour>();
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
    }

    private void OnEnable()
    {
        if (movement != null)
        {
            movement.Jumped += HandleJumped;
            movement.Landed += HandleLanded;
            movement.SlideStarted += HandleSlideStarted;
        }

        if (parkour != null)
        {
            parkour.ActionStarted += HandleParkourActionStarted;
        }
    }

    private void OnDisable()
    {
        if (movement != null)
        {
            movement.Jumped -= HandleJumped;
            movement.Landed -= HandleLanded;
            movement.SlideStarted -= HandleSlideStarted;
        }

        if (parkour != null)
        {
            parkour.ActionStarted -= HandleParkourActionStarted;
        }
    }

    private void Update()
    {
        TickFootsteps();
    }

    private void TickFootsteps()
    {
        if (movement == null || !movement.IsGrounded || !movement.HasMoveInput || movement.IsSliding)
        {
            stepTimer = 0f;
            return;
        }

        float speed = movement.CurrentPlanarSpeed;
        if (speed < 0.25f)
        {
            stepTimer = 0f;
            return;
        }

        float interval = movement.IsSprinting ? sprintStepInterval : speed > 3.2f ? runStepInterval : walkStepInterval;
        stepTimer -= Time.deltaTime;

        if (stepTimer > 0f)
        {
            return;
        }

        AudioClip[] clips = movement.IsSprinting ? sprintFootsteps : speed > 3.2f ? runFootsteps : walkFootsteps;
        PlayRandom(clips, 0.7f);
        stepTimer = interval;
    }

    private void HandleJumped()
    {
        Play(jumpClip, 0.9f);
    }

    private void HandleLanded(float impactSpeed)
    {
        Play(landingClip, Mathf.Clamp(impactSpeed / 16f, 0.45f, 1f));
    }

    private void HandleSlideStarted()
    {
        Play(slideClip, 0.9f);
    }

    private void HandleParkourActionStarted(PlayerParkour.ParkourAction action)
    {
        switch (action)
        {
            case PlayerParkour.ParkourAction.Vault:
                Play(vaultClip, 0.9f);
                break;
            case PlayerParkour.ParkourAction.Climb:
                Play(climbClip, 0.9f);
                break;
            case PlayerParkour.ParkourAction.WallRun:
                Play(wallRunClip, 0.75f);
                break;
            case PlayerParkour.ParkourAction.WallJump:
                Play(wallJumpClip, 0.9f);
                break;
        }
    }

    private void PlayRandom(AudioClip[] clips, float volume)
    {
        if (clips == null || clips.Length == 0)
        {
            return;
        }

        Play(clips[Random.Range(0, clips.Length)], volume);
    }

    private void Play(AudioClip clip, float volume)
    {
        if (clip != null && audioSource != null)
        {
            audioSource.PlayOneShot(clip, volume);
        }
    }
}
