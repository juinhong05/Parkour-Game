using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private FirstPersonCamera cameraController;
    [SerializeField] private GameManager gameManager;
    [SerializeField] private KeyCode pauseKey = KeyCode.Escape;

    public bool IsPaused { get; private set; }

    private void Start()
    {
        if (gameManager == null)
        {
            gameManager = GameManager.Instance;
        }

        SetPanel(pausePanel, false);
        SetPanel(settingsPanel, false);
    }

    private void Update()
    {
        if (!ParkourInput.PausePressedThisFrame(pauseKey))
        {
            return;
        }

        if (gameManager != null && (gameManager.IsInMainMenu || gameManager.CourseIsComplete))
        {
            return;
        }

        if (IsPaused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        SetPanel(pausePanel, true);
        SetPanel(settingsPanel, false);
        SetCursorLocked(false);
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SetPanel(pausePanel, false);
        SetPanel(settingsPanel, false);
        SetCursorLocked(true);
    }

    public void OpenSettings()
    {
        SetPanel(settingsPanel, true);
    }

    public void CloseSettings()
    {
        SetPanel(settingsPanel, false);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        SetPanel(pausePanel, false);
        SetPanel(settingsPanel, false);

        if (gameManager != null)
        {
            gameManager.RestartLevel();
            return;
        }

        Scene activeScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(activeScene.buildIndex);
    }

    public void Quit()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    private void SetCursorLocked(bool locked)
    {
        if (cameraController != null)
        {
            cameraController.SetCursorLocked(locked);
            return;
        }

        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    private static void SetPanel(GameObject panel, bool visible)
    {
        if (panel != null)
        {
            panel.SetActive(visible);
        }
    }
}
