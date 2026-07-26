using System;
using System.Collections;
using UnityEngine;

[DisallowMultipleComponent]
public class RespawnManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerMovement player;
    [SerializeField] private Transform startSpawnPoint;

    [Header("Respawn")]
    [SerializeField] private float fallY = -2.5f;
    [SerializeField] private float respawnDelay = 0.05f;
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
        if (player == null || isRespawning)
        {
            return;
        }

        if (player.transform.position.y <= fallY)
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
        if (isRespawning)
        {
            return;
        }

        if (GameManager.Instance != null && !GameManager.Instance.TrySpendLifeForRespawn())
        {
            return;
        }

        StartCoroutine(RespawnRoutine());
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
        SnapFirstPersonCameraToRespawnRotation();
    }

    private IEnumerator RespawnRoutine()
    {
        isRespawning = true;
        yield return new WaitForSeconds(respawnDelay);

        if (player == null)
        {
            isRespawning = false;
            yield break;
        }

        PlayerParkour parkour = player.GetComponent<PlayerParkour>();
        if (parkour != null)
        {
            parkour.CancelCurrentAction();
        }

        Vector3 spawnPosition = HasReachedCheckpoint ? latestRespawnPosition : startingPosition;
        Quaternion spawnRotation = HasReachedCheckpoint ? latestRespawnRotation : startingRotation;
        player.Teleport(spawnPosition, spawnRotation);
        SnapFirstPersonCameraToRespawnRotation();

        if (respawnEffectPrefab != null)
        {
            Instantiate(respawnEffectPrefab, spawnPosition, Quaternion.identity);
        }

        PlayerRespawned?.Invoke();
        isRespawning = false;
    }

    private void EnsurePlayer()
    {
        if (player == null)
        {
            player = FindAnyObjectByType<PlayerMovement>();
        }
    }

    private static Vector3 GetCheckpointRespawnPosition(Checkpoint checkpoint, PlayerMovement checkpointPlayer)
    {
        if (checkpointPlayer != null)
        {
            return checkpointPlayer.transform.position + Vector3.up * 0.05f;
        }

        return checkpoint.SpawnPosition;
    }

    private static Quaternion GetCheckpointRespawnRotation(Checkpoint checkpoint, PlayerMovement checkpointPlayer)
    {
        if (checkpointPlayer != null)
        {
            Vector3 euler = checkpointPlayer.transform.eulerAngles;
            return Quaternion.Euler(0f, euler.y, 0f);
        }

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
            firstPersonCamera.SnapToTargetRotation();
        }
    }
}
