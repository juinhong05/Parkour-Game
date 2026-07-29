using System;
using UnityEngine;

[DisallowMultipleComponent]
public class RespawnManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement player;
    [SerializeField] private Transform startSpawnPoint;

    [Header("Respawn")]
    [SerializeField] private float fallY = -2.5f;
    [SerializeField] private float respawnCooldown = 0.45f;
    [SerializeField] private float levelRestartCooldown = 0.9f;
    [SerializeField] private float checkpointCatchupDistance = 4f;
    [SerializeField] private ParticleSystem respawnEffectPrefab;

    public static RespawnManager Instance { get; private set; }
    public event Action<Checkpoint> CheckpointReached;
    public event Action PlayerRespawned;

    public Checkpoint CurrentCheckpoint { get; private set; }
    public bool HasReachedCheckpoint { get; private set; }

    private Vector3 startingPosition;
    private Quaternion startingRotation;
    private Vector3 latestRespawnPosition;
    private Quaternion latestRespawnRotation;
    private bool isRespawning;
    private float nextAllowedRespawnTime;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerMovement>();
        }

        if (player != null)
        {
            startingPosition = startSpawnPoint != null ? startSpawnPoint.position : player.transform.position;
            startingRotation = startSpawnPoint != null ? startSpawnPoint.rotation : player.transform.rotation;
            latestRespawnPosition = startingPosition;
            latestRespawnRotation = startingRotation;
        }
    }

    private void Update()
    {
        EnsurePlayer();
        if (player == null || isRespawning)
        {
            return;
        }

        if (GameManager.Instance != null && (GameManager.Instance.IsInMainMenu || GameManager.Instance.CourseIsComplete || GameManager.Instance.IsOutOfLives))
        {
            return;
        }

        if (player.transform.position.y <= fallY || IsPlayerTouchingFallRespawnSurface())
        {
            RespawnPlayer();
        }
    }

    public bool SetCheckpoint(Checkpoint checkpoint)
    {
        return SetCheckpoint(checkpoint, null);
    }

    public bool SetCheckpoint(Checkpoint checkpoint, PlayerMovement checkpointPlayer)
    {
        if (checkpoint == null)
        {
            return false;
        }

        if (CurrentCheckpoint == checkpoint)
        {
            latestRespawnPosition = GetCheckpointRespawnPosition(checkpoint, checkpointPlayer);
            latestRespawnRotation = GetCheckpointRespawnRotation(checkpoint, checkpointPlayer);
            return false;
        }

        int nextIndex = checkpoint.ProgressIndex;
        int currentIndex = CurrentCheckpoint != null ? CurrentCheckpoint.ProgressIndex : 0;
        bool checkpointOrderIsKnown = nextIndex > 0 && currentIndex > 0;

        if (CurrentCheckpoint != null && checkpointOrderIsKnown && nextIndex < currentIndex)
        {
            return false;
        }

        if (CurrentCheckpoint != null && CurrentCheckpoint != checkpoint)
        {
            CurrentCheckpoint.SetActiveVisual(false);
        }

        CurrentCheckpoint = checkpoint;
        HasReachedCheckpoint = true;
        latestRespawnPosition = GetCheckpointRespawnPosition(checkpoint, checkpointPlayer);
        latestRespawnRotation = GetCheckpointRespawnRotation(checkpoint, checkpointPlayer);
        CurrentCheckpoint.SetActiveVisual(true);
        CheckpointReached?.Invoke(checkpoint);
        return true;
    }

    public void RespawnPlayer()
    {
        if (isRespawning || Time.unscaledTime < nextAllowedRespawnTime)
        {
            return;
        }

        nextAllowedRespawnTime = Time.unscaledTime + respawnCooldown;

        if (GameManager.Instance != null && !GameManager.Instance.TrySpendLifeForRespawn())
        {
            nextAllowedRespawnTime = Time.unscaledTime + levelRestartCooldown;
            return;
        }

        TeleportPlayerToRespawnPoint();
    }

    public void SuppressRespawnForSeconds(float seconds)
    {
        nextAllowedRespawnTime = Mathf.Max(nextAllowedRespawnTime, Time.unscaledTime + Mathf.Max(0f, seconds));
    }

    public void SetLevelStart(Transform spawnPoint)
    {
        if (spawnPoint == null)
        {
            return;
        }

        startSpawnPoint = spawnPoint;
        SetLevelStart(spawnPoint.position, spawnPoint.rotation);
    }

    public void SetLevelStart(Vector3 position, Quaternion rotation)
    {
        startingPosition = position;
        startingRotation = rotation;
        latestRespawnPosition = startingPosition;
        latestRespawnRotation = startingRotation;
        ResetCheckpointProgress();
    }

    public void ResetCheckpointProgress()
    {
        if (CurrentCheckpoint != null)
        {
            CurrentCheckpoint.SetActiveVisual(false);
        }

        CurrentCheckpoint = null;
        HasReachedCheckpoint = false;
        latestRespawnPosition = startingPosition;
        latestRespawnRotation = startingRotation;
    }

    public void TeleportToLevelStart()
    {
        EnsurePlayer();
        if (player == null)
        {
            return;
        }

        PlayerParkour parkour = player.GetComponent<PlayerParkour>();
        if (parkour != null)
        {
            parkour.CancelCurrentAction();
        }

        player.Teleport(startingPosition, startingRotation);
        nextAllowedRespawnTime = Time.unscaledTime + levelRestartCooldown;
        SnapFirstPersonCameraToRespawnRotation();
    }

    public void ForceTeleportToLevelStart(Transform spawnPoint, float suppressRespawnSeconds)
    {
        if (spawnPoint != null)
        {
            SetLevelStart(spawnPoint);
        }

        SuppressRespawnForSeconds(suppressRespawnSeconds);
        TeleportToLevelStart();
        SuppressRespawnForSeconds(suppressRespawnSeconds);
    }

    private void TeleportPlayerToRespawnPoint()
    {
        isRespawning = true;
        EnsurePlayer();
        if (player == null)
        {
            isRespawning = false;
            return;
        }

        PlayerParkour parkour = player.GetComponent<PlayerParkour>();
        if (parkour != null)
        {
            parkour.CancelCurrentAction();
        }

        Vector3 spawnPosition = startingPosition;
        Quaternion spawnRotation = startingRotation;
        player.Teleport(spawnPosition, spawnRotation);
        SnapFirstPersonCameraToRespawnRotation();

        if (respawnEffectPrefab != null)
        {
            Instantiate(respawnEffectPrefab, spawnPosition, Quaternion.identity);
        }

        PlayerRespawned?.Invoke();
        isRespawning = false;
    }

    private bool IsPlayerTouchingFallRespawnSurface()
    {
        EnsurePlayer();
        if (player == null || player.Controller == null)
        {
            return false;
        }

        Bounds bounds = player.Controller.bounds;
        Vector3 center = new Vector3(bounds.center.x, bounds.min.y + 0.12f, bounds.center.z);
        Vector3 halfExtents = new Vector3(Mathf.Max(0.45f, bounds.extents.x + 0.08f), 0.22f, Mathf.Max(0.45f, bounds.extents.z + 0.08f));
        Collider[] colliders = Physics.OverlapBox(center, halfExtents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < colliders.Length; i++)
        {
            if (colliders[i] != null && colliders[i].GetComponentInParent<FallRespawnSurface>() != null)
            {
                return true;
            }
        }

        return false;
    }

    private void EnsurePlayer()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerMovement>();
        }
    }

    private void RefreshCheckpointFromPlayerProgress()
    {
        EnsurePlayer();
        if (player == null)
        {
            return;
        }

        Checkpoint bestCheckpoint = FindBestPassedCheckpoint(player.transform.position);
        if (bestCheckpoint != null)
        {
            SetCheckpoint(bestCheckpoint);
        }
    }

    private Checkpoint FindBestPassedCheckpoint(Vector3 playerPosition)
    {
        Checkpoint[] checkpoints = FindObjectsByType<Checkpoint>(FindObjectsInactive.Include);
        if (checkpoints == null || checkpoints.Length == 0)
        {
            return null;
        }

        int currentLevelNumber = GameManager.Instance != null ? GameManager.Instance.CurrentLevelNumber : 1;
        float playerProgress = PlanarDistance(startingPosition, playerPosition);
        Checkpoint bestCheckpoint = CurrentCheckpoint;
        int bestIndex = bestCheckpoint != null ? bestCheckpoint.ProgressIndex : 0;
        float bestProgress = bestCheckpoint != null ? PlanarDistance(startingPosition, bestCheckpoint.SpawnPosition) : -1f;

        for (int i = 0; i < checkpoints.Length; i++)
        {
            Checkpoint checkpoint = checkpoints[i];
            if (checkpoint == null || !checkpoint.gameObject.activeInHierarchy)
            {
                continue;
            }

            int checkpointIndex = checkpoint.ProgressIndex;
            if (!CheckpointMatchesCurrentLevel(checkpointIndex, currentLevelNumber))
            {
                continue;
            }

            float checkpointProgress = PlanarDistance(startingPosition, checkpoint.SpawnPosition);
            if (checkpointProgress > playerProgress + checkpointCatchupDistance)
            {
                continue;
            }

            if (checkpointIndex > bestIndex || (checkpointIndex == bestIndex && checkpointProgress > bestProgress))
            {
                bestCheckpoint = checkpoint;
                bestIndex = checkpointIndex;
                bestProgress = checkpointProgress;
            }
        }

        return bestCheckpoint;
    }

    private static bool CheckpointMatchesCurrentLevel(int checkpointIndex, int currentLevelNumber)
    {
        if (checkpointIndex <= 0)
        {
            return true;
        }

        switch (currentLevelNumber)
        {
            case 1:
                return checkpointIndex >= 1 && checkpointIndex <= 8;
            case 2:
                return checkpointIndex >= 9 && checkpointIndex <= 12;
            case 3:
                return checkpointIndex >= 13 && checkpointIndex <= 17;
            default:
                return true;
        }
    }

    private static float PlanarDistance(Vector3 a, Vector3 b)
    {
        float x = a.x - b.x;
        float z = a.z - b.z;
        return Mathf.Sqrt(x * x + z * z);
    }

    private static Vector3 GetCheckpointRespawnPosition(Checkpoint checkpoint, PlayerMovement checkpointPlayer)
    {
        return checkpoint.SpawnPosition;
    }

    private static Quaternion GetCheckpointRespawnRotation(Checkpoint checkpoint, PlayerMovement checkpointPlayer)
    {
        return checkpoint.SpawnRotation;
    }

    private static void SnapFirstPersonCameraToRespawnRotation()
    {
        if (Camera.main == null)
        {
            return;
        }

        FirstPersonCamera firstPersonCamera = Camera.main.GetComponent<FirstPersonCamera>();
        if (firstPersonCamera != null)
        {
            firstPersonCamera.SnapToTargetPositionAndRotation();
        }
    }
}
