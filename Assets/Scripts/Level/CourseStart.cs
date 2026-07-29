using UnityEngine;

[RequireComponent(typeof(Collider))]
[DisallowMultipleComponent]
public class CourseStart : MonoBehaviour
{
    [SerializeField] private GameManager gameManager;
    [SerializeField] private int levelNumber;
    [SerializeField] private bool startOnlyOnce = true;

    private bool hasStarted;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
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
        if (startOnlyOnce && hasStarted)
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

        if (gameManager != null)
        {
            if (levelNumber > 0 && gameManager.CurrentLevelNumber != levelNumber)
            {
                return;
            }

            hasStarted = true;
            gameManager.BeginCourse();
        }
        else if (GameTimer.Instance != null)
        {
            hasStarted = true;
            GameTimer.Instance.StartTimer(true);
        }
    }

    public void ResetStartTrigger()
    {
        hasStarted = false;
    }

    public void Configure(GameManager manager, int level, bool onlyOnce)
    {
        gameManager = manager;
        levelNumber = Mathf.Max(1, level);
        startOnlyOnce = onlyOnce;
        hasStarted = false;
    }
}
