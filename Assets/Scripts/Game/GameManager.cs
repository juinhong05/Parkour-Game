using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameTimer timer;
    [SerializeField] private FirstPersonCamera cameraController;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private RespawnManager respawnManager;

    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject instructionsPanel;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Levels And Lives")]
    [SerializeField] private Transform[] levelStartPoints;
    [SerializeField] private int maxLivesPerLevel = 3;
    [SerializeField] private TMP_Text levelText;
    [SerializeField] private TMP_Text livesText;

    [Header("Completion Text")]
    [SerializeField] private string completionMessageFormat = "Congratulations! You have completed Level {0}.";
    [SerializeField] private TMP_Text completionMessageText;
    [SerializeField] private TMP_Text finalTimeText;
    [SerializeField] private TMP_Text finalBestTimeText;
    [SerializeField] private TMP_Text newBestText;
    [SerializeField] private Button nextLevelButton;
    [SerializeField] private TMP_Text nextLevelButtonText;

    [Header("Startup")]
    [SerializeField] private bool showMainMenuOnStart = true;

    public static GameManager Instance { get; private set; }
    public event Action CourseStarted;
    public event Action CourseCompleted;

    public bool CourseIsRunning { get; private set; }
    public bool CourseIsComplete { get; private set; }
    public bool IsInMainMenu { get; private set; }
    public int CurrentLevelIndex { get; private set; }
    public int CurrentLevelNumber => CurrentLevelIndex + 1;
    public int TotalLevels => levelStartPoints != null && levelStartPoints.Length > 0 ? levelStartPoints.Length : 1;
    public int LivesRemaining { get; private set; }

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
        CacheReferences();
        PrepareLevel(0, false);

        if (showMainMenuOnStart)
        {
            ShowMainMenu();
        }
        else
        {
            StartGameplay();
        }
    }

    public void Play()
    {
        StartGameplay();
    }

    public void StartGameplay()
    {
        CacheReferences();
        EnsureHud();
        IsInMainMenu = false;
        SetPanel(mainMenuPanel, false);
        SetPanel(settingsPanel, false);
        SetPanel(completionPanel, false);
        SetPanel(hudPanel, true);
        SetPanel(instructionsPanel, true);
        Time.timeScale = 1f;
        SetCursorLocked(true);
        PrepareLevel(0, true);
    }

    public void BeginCourse()
    {
        if (CourseIsRunning || CourseIsComplete)
        {
            return;
        }

        CourseIsRunning = true;
        SetPanel(instructionsPanel, false);

        if (timer != null)
        {
            timer.StartTimer(true);
        }

        CourseStarted?.Invoke();
    }

    public void CompleteCourse()
    {
        CompleteCourse(0);
    }

    public void CompleteCourse(int finishedLevelNumber)
    {
        if (CourseIsComplete)
        {
            return;
        }

        if (finishedLevelNumber > 0 && finishedLevelNumber != CurrentLevelNumber)
        {
            return;
        }

        CourseIsComplete = true;
        CourseIsRunning = false;

        float previousBest = timer != null ? timer.BestTime : -1f;
        float finalTime = timer != null ? timer.CompleteTimer() : 0f;
        bool isNewBest = timer != null && (previousBest < 0f || finalTime < previousBest);
        EnsureCompletionPopup();

        if (completionMessageText != null)
        {
            completionMessageText.text = string.Format(completionMessageFormat, CurrentLevelNumber);
        }

        if (finalTimeText != null)
        {
            finalTimeText.text = $"Final Time {GameTimer.FormatTime(finalTime)}";
        }

        if (finalBestTimeText != null && timer != null)
        {
            finalBestTimeText.text = $"Best Time {GameTimer.FormatTime(timer.BestTime)}";
        }

        if (newBestText != null)
        {
            newBestText.gameObject.SetActive(isNewBest);
        }

        RefreshCompletionButtons();
        SetPanel(completionPanel, true);
        SetCursorLocked(false);
        Time.timeScale = 0f;
        CourseCompleted?.Invoke();
    }

    public void NextLevel()
    {
        if (CurrentLevelIndex + 1 >= TotalLevels)
        {
            return;
        }

        SetPanel(completionPanel, false);
        SetPanel(hudPanel, true);
        SetPanel(instructionsPanel, true);
        Time.timeScale = 1f;
        SetCursorLocked(true);
        PrepareLevel(CurrentLevelIndex + 1, true);
    }

    public bool TrySpendLifeForRespawn()
    {
        if (CourseIsComplete || maxLivesPerLevel <= 0)
        {
            return true;
        }

        if (LivesRemaining <= 0)
        {
            LivesRemaining = maxLivesPerLevel;
        }

        LivesRemaining = Mathf.Max(0, LivesRemaining - 1);
        RefreshHudText();

        if (LivesRemaining > 0)
        {
            return true;
        }

        RestartCurrentLevel();
        return false;
    }

    public void ShowMainMenu()
    {
        IsInMainMenu = true;
        CourseIsRunning = false;
        CourseIsComplete = false;
        SetPanel(mainMenuPanel, true);
        SetPanel(hudPanel, false);
        SetPanel(instructionsPanel, false);
        SetPanel(completionPanel, false);
        SetPanel(settingsPanel, false);
        Time.timeScale = 0f;
        SetCursorLocked(false);
    }

    public void OpenSettings()
    {
        SetPanel(settingsPanel, true);
    }

    public void CloseSettings()
    {
        SetPanel(settingsPanel, false);
    }

    public void RestartLevel()
    {
        RestartCurrentLevel();
    }

    public void RestartCurrentLevel()
    {
        Time.timeScale = 1f;
        SetPanel(completionPanel, false);
        SetPanel(hudPanel, true);
        SetPanel(instructionsPanel, true);
        SetCursorLocked(true);
        PrepareLevel(CurrentLevelIndex, true);
    }

    public void ReloadScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame()
    {
        Application.Quit();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("MasterVolume", AudioListener.volume);
    }

    public void SetMouseSensitivity(float value)
    {
        if (cameraController != null)
        {
            cameraController.MouseSensitivity = value;
        }
        else
        {
            PlayerPrefs.SetFloat("MouseSensitivity", Mathf.Max(0.05f, value));
        }
    }

    public void SetGraphicsQuality(int qualityIndex)
    {
        int clampedIndex = Mathf.Clamp(qualityIndex, 0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(clampedIndex, true);
        PlayerPrefs.SetInt("GraphicsQuality", clampedIndex);
    }

    private void CacheReferences()
    {
        if (timer == null)
        {
            timer = GameTimer.Instance;
        }

        if (player == null)
        {
            player = FindAnyObjectByType<PlayerMovement>();
        }

        if (respawnManager == null)
        {
            respawnManager = RespawnManager.Instance != null ? RespawnManager.Instance : FindAnyObjectByType<RespawnManager>();
        }

        if (cameraController == null && Camera.main != null)
        {
            cameraController = Camera.main.GetComponent<FirstPersonCamera>();
        }

        DiscoverLevelStartPointsIfNeeded();
    }

    private void DiscoverLevelStartPointsIfNeeded()
    {
        if (HasEnoughAssignedLevelStarts())
        {
            return;
        }

        bool hasGeneratedLaterLevels =
            GameObject.Find("Level 2 Start Platform") != null ||
            GameObject.Find("Level 2 Finish Area") != null ||
            GameObject.Find("Level 2 Start Spawn Point") != null ||
            GameObject.Find("Level 3 Start Platform") != null ||
            GameObject.Find("Level 3 Finish Area") != null ||
            GameObject.Find("Level 3 Start Spawn Point") != null;

        if (!hasGeneratedLaterLevels)
        {
            return;
        }

        levelStartPoints = new[]
        {
            FindOrCreateLevelStart("Level 1 Start Spawn Point", "Start Spawn Point", new Vector3(0f, 1.1f, -2.4f)),
            FindOrCreateLevelStart("Level 2 Start Spawn Point", null, new Vector3(80f, 1.1f, -2.4f)),
            FindOrCreateLevelStart("Level 3 Start Spawn Point", null, new Vector3(160f, 1.1f, -2.4f))
        };
    }

    private bool HasEnoughAssignedLevelStarts()
    {
        if (levelStartPoints == null || levelStartPoints.Length < 2)
        {
            return false;
        }

        for (int i = 0; i < levelStartPoints.Length; i++)
        {
            if (levelStartPoints[i] == null)
            {
                return false;
            }
        }

        return true;
    }

    private Transform FindOrCreateLevelStart(string primaryName, string fallbackName, Vector3 fallbackPosition)
    {
        GameObject startObject = GameObject.Find(primaryName);
        if (startObject == null && !string.IsNullOrWhiteSpace(fallbackName))
        {
            startObject = GameObject.Find(fallbackName);
        }

        if (startObject == null)
        {
            startObject = new GameObject(primaryName);
            startObject.transform.SetParent(transform);
            startObject.transform.SetPositionAndRotation(fallbackPosition, Quaternion.identity);
        }

        return startObject.transform;
    }

    private void PrepareLevel(int levelIndex, bool teleportPlayer)
    {
        CacheReferences();
        CurrentLevelIndex = Mathf.Clamp(levelIndex, 0, TotalLevels - 1);
        LivesRemaining = Mathf.Max(1, maxLivesPerLevel);
        CourseIsRunning = false;
        CourseIsComplete = false;

        if (timer != null)
        {
            timer.SetCustomBestTimeKey($"ParkourBestTime_Level_{CurrentLevelNumber}");
            timer.ResetTimer();
        }

        if (respawnManager != null)
        {
            Transform levelStart = GetCurrentLevelStart();
            if (levelStart != null)
            {
                respawnManager.SetLevelStart(levelStart);
            }
            else
            {
                respawnManager.ResetCheckpointProgress();
            }

            if (teleportPlayer)
            {
                respawnManager.TeleportToLevelStart();
            }
        }

        ResetLevelTriggers();
        RefreshHudText();
    }

    private Transform GetCurrentLevelStart()
    {
        if (levelStartPoints == null || levelStartPoints.Length == 0)
        {
            return null;
        }

        int index = Mathf.Clamp(CurrentLevelIndex, 0, levelStartPoints.Length - 1);
        return levelStartPoints[index];
    }

    private void ResetLevelTriggers()
    {
        CourseStart[] startTriggers = FindObjectsByType<CourseStart>(FindObjectsInactive.Include);
        for (int i = 0; i < startTriggers.Length; i++)
        {
            if (startTriggers[i] != null)
            {
                startTriggers[i].ResetStartTrigger();
            }
        }

        FinishArea[] finishAreas = FindObjectsByType<FinishArea>(FindObjectsInactive.Include);
        for (int i = 0; i < finishAreas.Length; i++)
        {
            if (finishAreas[i] != null)
            {
                finishAreas[i].ResetCompletion();
            }
        }
    }

    private void EnsureHud()
    {
        if (levelText != null && livesText != null)
        {
            return;
        }

        Transform parent = hudPanel != null ? hudPanel.transform : null;
        if (parent == null)
        {
            Canvas canvas = GetOrCreateRuntimeCanvas();
            GameObject hudObject = new GameObject("Runtime HUD", typeof(RectTransform));
            hudObject.transform.SetParent(canvas.transform, false);
            RectTransform hudRect = hudObject.GetComponent<RectTransform>();
            hudRect.anchorMin = Vector2.zero;
            hudRect.anchorMax = Vector2.one;
            hudRect.offsetMin = Vector2.zero;
            hudRect.offsetMax = Vector2.zero;
            hudPanel = hudObject;
            parent = hudObject.transform;
        }

        if (levelText == null)
        {
            levelText = CreateHudText(parent, "Level Text", new Vector2(24f, -24f));
        }

        if (livesText == null)
        {
            livesText = CreateHudText(parent, "Lives Text", new Vector2(24f, -62f));
        }
    }

    private void RefreshHudText()
    {
        EnsureHud();

        if (levelText != null)
        {
            levelText.text = $"Level {CurrentLevelNumber}/{TotalLevels}";
        }

        if (livesText != null)
        {
            livesText.text = $"Lives {LivesRemaining}/{Mathf.Max(1, maxLivesPerLevel)}";
        }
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

    private void EnsureCompletionPopup()
    {
        if (completionPanel != null && completionMessageText != null && nextLevelButton != null)
        {
            return;
        }

        Canvas canvas = GetOrCreateRuntimeCanvas();
        EnsureEventSystem();

        GameObject overlay = new GameObject("Completion Popup", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(canvas.transform, false);
        RectTransform overlayRect = overlay.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        Image overlayImage = overlay.GetComponent<Image>();
        overlayImage.color = new Color(0f, 0f, 0f, 0.62f);

        GameObject popup = new GameObject("Completion Box", typeof(RectTransform), typeof(Image));
        popup.transform.SetParent(overlay.transform, false);
        RectTransform popupRect = popup.GetComponent<RectTransform>();
        popupRect.anchorMin = new Vector2(0.5f, 0.5f);
        popupRect.anchorMax = new Vector2(0.5f, 0.5f);
        popupRect.pivot = new Vector2(0.5f, 0.5f);
        popupRect.sizeDelta = new Vector2(700f, 430f);
        popupRect.anchoredPosition = Vector2.zero;

        Image popupImage = popup.GetComponent<Image>();
        popupImage.color = new Color(0.06f, 0.08f, 0.1f, 0.96f);

        completionMessageText = CreatePopupText(popup.transform, "Completion Message", string.Format(completionMessageFormat, CurrentLevelNumber), 34f, FontStyles.Bold, new Vector2(0f, 135f), new Vector2(600f, 95f));
        finalTimeText = CreatePopupText(popup.transform, "Final Time Text", "Final Time 00:00.00", 24f, FontStyles.Normal, new Vector2(0f, 55f), new Vector2(600f, 42f));
        finalBestTimeText = CreatePopupText(popup.transform, "Best Time Text", "Best Time --:--.--", 22f, FontStyles.Normal, new Vector2(0f, 12f), new Vector2(600f, 40f));
        newBestText = CreatePopupText(popup.transform, "New Best Text", "New Best Time", 22f, FontStyles.Bold, new Vector2(0f, -32f), new Vector2(600f, 40f));
        newBestText.color = new Color(1f, 0.86f, 0.22f);

        nextLevelButton = CreatePopupButton(popup.transform, "Next Level Button", "Next Level", new Vector2(-210f, -145f));
        nextLevelButton.onClick.AddListener(NextLevel);
        nextLevelButtonText = nextLevelButton.GetComponentInChildren<TMP_Text>();

        Button restartButton = CreatePopupButton(popup.transform, "Restart Button", "Restart", new Vector2(0f, -145f));
        restartButton.onClick.AddListener(RestartLevel);

        Button quitButton = CreatePopupButton(popup.transform, "Quit Button", "Quit", new Vector2(210f, -145f));
        quitButton.onClick.AddListener(QuitGame);

        completionPanel = overlay;
        completionPanel.SetActive(false);
    }

    private void RefreshCompletionButtons()
    {
        bool hasNextLevel = CurrentLevelIndex + 1 < TotalLevels;

        if (nextLevelButton != null)
        {
            nextLevelButton.gameObject.SetActive(hasNextLevel);
        }

        if (nextLevelButtonText != null)
        {
            nextLevelButtonText.text = "Next Level";
        }
    }

    private static Canvas GetOrCreateRuntimeCanvas()
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas != null)
        {
            return canvas;
        }

        GameObject canvasObject = new GameObject("Runtime UI Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    private static TMP_Text CreateHudText(Transform parent, string objectName, Vector2 offset)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        RectTransform rectTransform = textObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(0f, 1f);
        rectTransform.pivot = new Vector2(0f, 1f);
        rectTransform.sizeDelta = new Vector2(300f, 34f);
        rectTransform.anchoredPosition = offset;

        TMP_Text label = textObject.GetComponent<TMP_Text>();
        label.fontSize = 24f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Left;
        label.color = Color.white;
        label.raycastTarget = false;
        return label;
    }

    private static TMP_Text CreatePopupText(Transform parent, string objectName, string text, float fontSize, FontStyles fontStyle, Vector2 position, Vector2 size)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);

        RectTransform rectTransform = textObject.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.sizeDelta = size;
        rectTransform.anchoredPosition = position;

        TMP_Text label = textObject.GetComponent<TMP_Text>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = fontStyle;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.color = Color.white;
        return label;
    }

    private static Button CreatePopupButton(Transform parent, string objectName, string labelText, Vector2 position)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = new Vector2(180f, 52f);
        buttonRect.anchoredPosition = position;

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = new Color(0.1f, 0.52f, 0.95f, 1f);

        TMP_Text label = CreatePopupText(buttonObject.transform, "Label", labelText, 21f, FontStyles.Bold, Vector2.zero, new Vector2(170f, 44f));
        label.raycastTarget = false;

        return buttonObject.GetComponent<Button>();
    }

    private static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() != null)
        {
            return;
        }

        GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));

#if ENABLE_INPUT_SYSTEM
        eventSystemObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
        eventSystemObject.AddComponent<StandaloneInputModule>();
#endif
    }
}
