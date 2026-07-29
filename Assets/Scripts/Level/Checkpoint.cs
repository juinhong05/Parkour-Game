using UnityEngine;

[RequireComponent(typeof(Collider))]
[DisallowMultipleComponent]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private int checkpointIndex;
    [SerializeField] private string checkpointName = "Checkpoint";
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Renderer[] visualRenderers;
    [SerializeField] private Color inactiveColor = new Color(0.15f, 0.55f, 1f, 0.12f);
    [SerializeField] private Color activeColor = new Color(0.2f, 1f, 0.45f, 0.25f);
    [SerializeField] private bool useProximityFallback = true;
    [SerializeField] private float proximityCheckInterval = 0.08f;
    [SerializeField] private ParticleSystem checkpointEffectPrefab;
    [SerializeField] private AudioClip checkpointSound;

    private readonly MaterialPropertyBlock propertyBlock = new MaterialPropertyBlock();
    private AudioSource audioSource;
    private Collider triggerCollider;
    private PlayerMovement cachedPlayer;
    private float nextProximityCheckTime;
    private bool effectsPlayed;

    public int CheckpointIndex => checkpointIndex;
    public int ProgressIndex => GetProgressIndex();
    public string CheckpointName => checkpointName;
    public Vector3 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position + Vector3.up;
    public Quaternion SpawnRotation => spawnPoint != null ? spawnPoint.rotation : transform.rotation;

    public void Configure(int index, string displayName, Transform respawnPoint, Renderer[] renderers)
    {
        checkpointIndex = Mathf.Max(0, index);
        checkpointName = string.IsNullOrWhiteSpace(displayName) ? $"Checkpoint {checkpointIndex:00}" : displayName;
        spawnPoint = respawnPoint;
        visualRenderers = renderers ?? GetComponentsInChildren<Renderer>();
        SetActiveVisual(false);
    }

    private void Reset()
    {
        Collider trigger = GetComponent<Collider>();
        trigger.isTrigger = true;
        visualRenderers = GetComponentsInChildren<Renderer>();
    }

    private void Awake()
    {
        triggerCollider = GetComponent<Collider>();
        triggerCollider.isTrigger = true;
        audioSource = GetComponent<AudioSource>();
        SetActiveVisual(false);
    }

    private void Start()
    {
        cachedPlayer = FindAnyObjectByType<PlayerMovement>();
    }

    private void Update()
    {
        if (!useProximityFallback || RespawnManager.Instance == null || Time.time < nextProximityCheckTime)
        {
            return;
        }

        nextProximityCheckTime = Time.time + proximityCheckInterval;

        if (cachedPlayer == null)
        {
            cachedPlayer = FindAnyObjectByType<PlayerMovement>();
        }

        if (cachedPlayer != null && IsPlayerInsideCheckpoint(cachedPlayer))
        {
            ActivateCheckpoint(cachedPlayer);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        TryActivateFromCollider(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryActivateFromCollider(other);
    }

    private void TryActivateFromCollider(Collider other)
    {
        if (!other.TryGetComponent(out PlayerMovement player))
        {
            player = other.GetComponentInParent<PlayerMovement>();
        }

        if (player != null && RespawnManager.Instance != null)
        {
            ActivateCheckpoint(player);
        }
    }

    private void ActivateCheckpoint(PlayerMovement player)
    {
        cachedPlayer = player;
        bool accepted = RespawnManager.Instance.SetCheckpoint(this, player);

        if (!accepted || effectsPlayed)
        {
            return;
        }

        effectsPlayed = true;

        if (checkpointEffectPrefab != null)
        {
            Instantiate(checkpointEffectPrefab, transform.position, Quaternion.identity);
        }

        if (checkpointSound != null)
        {
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }

            audioSource.PlayOneShot(checkpointSound);
        }
    }

    private bool IsPlayerInsideCheckpoint(PlayerMovement player)
    {
        if (triggerCollider == null)
        {
            return false;
        }

        Bounds bounds = triggerCollider.bounds;
        Vector3 feet = player.transform.position;
        Vector3 chest = feet + Vector3.up * 0.9f;
        Vector3 closest = bounds.ClosestPoint(chest);
        return bounds.Contains(feet) || bounds.Contains(chest) || (closest - chest).sqrMagnitude <= 0.16f;
    }

    private int GetProgressIndex()
    {
        if (checkpointIndex > 0)
        {
            return checkpointIndex;
        }

        int parsedIndex = TryReadFirstPositiveInteger(checkpointName);
        if (parsedIndex > 0)
        {
            return parsedIndex;
        }

        return TryReadFirstPositiveInteger(gameObject.name);
    }

    private static int TryReadFirstPositiveInteger(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        int value = 0;
        bool readingNumber = false;

        for (int i = 0; i < text.Length; i++)
        {
            char current = text[i];
            if (current >= '0' && current <= '9')
            {
                readingNumber = true;
                value = value * 10 + current - '0';
                continue;
            }

            if (readingNumber)
            {
                break;
            }
        }

        return value;
    }

    public void SetActiveVisual(bool active)
    {
        if (visualRenderers == null || visualRenderers.Length == 0)
        {
            visualRenderers = GetComponentsInChildren<Renderer>();
        }

        Color color = active ? activeColor : inactiveColor;
        for (int i = 0; i < visualRenderers.Length; i++)
        {
            if (visualRenderers[i] == null)
            {
                continue;
            }

            visualRenderers[i].GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor("_BaseColor", color);
            propertyBlock.SetColor("_Color", color);
            visualRenderers[i].SetPropertyBlock(propertyBlock);
        }
    }
}
