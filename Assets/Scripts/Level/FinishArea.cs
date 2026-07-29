using UnityEngine;

[RequireComponent(typeof(Collider))]
[DisallowMultipleComponent]
public class FinishArea : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private int levelNumber;
    [SerializeField] private ParticleSystem finishEffectPrefab;
    [SerializeField] private AudioClip finishSound;

    private bool completed;
    private AudioSource audioSource;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        if (gameManager == null)
        {
            gameManager = GameManager.Instance;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (completed && gameManager != null && gameManager.CourseIsComplete)
        {
            return;
        }

        if (!other.TryGetComponent(out PlayerMovement player))
        {
            player = other.GetComponentInParent<PlayerMovement>();
        }

        if (player == null)
        {
            return;
        }

        if (gameManager != null && levelNumber > 0 && gameManager.CurrentLevelNumber != levelNumber)
        {
            return;
        }

        completed = true;

        if (finishEffectPrefab != null)
        {
            Instantiate(finishEffectPrefab, transform.position, Quaternion.identity);
        }

        if (finishSound != null)
        {
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }

            audioSource.PlayOneShot(finishSound);
        }

        if (gameManager != null)
        {
            gameManager.CompleteCourse(levelNumber);
        }
    }

    public void ResetCompletion()
    {
        completed = false;
    }

    public void Configure(GameManager manager, int level)
    {
        gameManager = manager;
        levelNumber = Mathf.Max(1, level);
        completed = false;
    }
}
