using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

[DisallowMultipleComponent]
public class GameManager : MonoBehaviour
{
    private const float LevelStartTeleportRepeatSeconds = 0.25f;
    private const float RespawnCooldownDuringTeleportSeconds = 0.2f;

    [Header("References")]
    [SerializeField] private GameTimer timer;
    [SerializeField] private FirstPersonCamera cameraController;
    [SerializeField] private FirstPersonBodyAnimator bodyAnimator;
    [SerializeField] private PlayerMovement player;
    [SerializeField] private RespawnManager respawnManager;

    [Header("Panels")]
    [SerializeField] private string gameTitle = "Fantastic Parkour";
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject instructionsPanel;
    [SerializeField] private GameObject completionPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject outOfLivesPanel;

    [Header("Levels And Lives")]
    [SerializeField, Min(1)] private int totalLevels = 3;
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
    public bool IsOutOfLives { get; private set; }
    public int CurrentLevelIndex { get; private set; }
    public int CurrentLevelNumber => CurrentLevelIndex + 1;
    public int TotalLevels => Mathf.Max(1, Mathf.Max(totalLevels, levelStartPoints != null ? levelStartPoints.Length : 0));
    public int LivesRemaining { get; private set; }

    private GameObject levelsPanel;
    private GameObject skinPanel;
    private TMP_Text volumeValueText;
    private TMP_Text sensitivityValueText;
    private TMP_Text graphicsValueText;
    private int selectedStartLevelIndex;
    private float suppressLifeLossUntil;
    private bool isChangingLevel;
    private int pendingLevelStartTeleportIndex = -1;
    private float pendingLevelStartTeleportUntil;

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
        EnsureMainMenu();
        EnsureHud();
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

    private void LateUpdate()
    {
        ProcessPendingLevelStartTeleport();

        if (IsInMainMenu || CourseIsComplete)
        {
            ForceCursorUnlocked();
        }

        if (IsOutOfLives)
        {
            ForceCursorUnlocked();
        }
    }

    public void Play()
    {
        selectedStartLevelIndex = 0;
        StartGameplay();
    }

    public void StartGameplay()
    {
        CacheReferences();
        EnsureMainMenu();
        EnsureHud();
        IsInMainMenu = false;
        SetPanel(mainMenuPanel, false);
        SetPanel(settingsPanel, false);
        SetPanel(levelsPanel, false);
        SetPanel(skinPanel, false);
        SetPanel(completionPanel, false);
        SetPanel(outOfLivesPanel, false);
        SetPanel(hudPanel, true);
        SetPanel(instructionsPanel, true);
        IsOutOfLives = false;
        Time.timeScale = 1f;
        SetCursorLocked(true);
        PrepareLevel(selectedStartLevelIndex, true);
    }

    public void StartLevel(int levelNumber)
    {
        CacheReferences();
        selectedStartLevelIndex = Mathf.Clamp(levelNumber - 1, 0, TotalLevels - 1);
        StartGameplay();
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
        IsOutOfLives = false;
        isChangingLevel = false;
        pendingLevelStartTeleportIndex = -1;
        pendingLevelStartTeleportUntil = 0f;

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
        SetPanel(settingsPanel, false);
        SetPanel(levelsPanel, false);
        SetPanel(skinPanel, false);
        SetPanel(outOfLivesPanel, false);
        SetPanel(hudPanel, false);
        SetPanel(instructionsPanel, false);
        SetPanel(completionPanel, true);
        SetCursorLocked(false);
        Time.timeScale = 0f;
        CourseCompleted?.Invoke();
    }

    public void NextLevel()
    {
        if (isChangingLevel)
        {
            BeginLevelStartTeleport(pendingLevelStartTeleportIndex >= 0 ? pendingLevelStartTeleportIndex : CurrentLevelIndex, 2.5f);
            return;
        }

        CacheReferences();
        int nextLevelIndex = CurrentLevelIndex + 1;
        if (nextLevelIndex >= TotalLevels)
        {
            isChangingLevel = false;
            return;
        }

        isChangingLevel = true;
        pendingLevelStartTeleportIndex = -1;
        pendingLevelStartTeleportUntil = 0f;
        selectedStartLevelIndex = nextLevelIndex;
        CourseIsComplete = false;
        IsOutOfLives = false;
        SetPanel(completionPanel, false);
        SetPanel(outOfLivesPanel, false);
        SetPanel(settingsPanel, false);
        SetPanel(levelsPanel, false);
        SetPanel(skinPanel, false);
        SetPanel(hudPanel, true);
        SetPanel(instructionsPanel, true);
        Time.timeScale = 1f;
        SetCursorLocked(true);
        PrepareLevel(nextLevelIndex, false);
        BeginLevelStartTeleport(nextLevelIndex, 2.5f);
        ResetLivesToFull();
        RefreshHudText();
    }

    public bool TrySpendLifeForRespawn()
    {
        if (Time.unscaledTime < suppressLifeLossUntil)
        {
            ResetLivesToFull();
            RefreshHudText();
            return true;
        }

        if (CourseIsComplete || IsInMainMenu || IsOutOfLives || maxLivesPerLevel <= 0)
        {
            return false;
        }

        if (LivesRemaining <= 1)
        {
            LivesRemaining = 0;
            RefreshHudText();
            ShowOutOfLivesPopup();
            return false;
        }

        LivesRemaining = Mathf.Max(1, LivesRemaining - 1);
        RefreshHudText();
        return true;
    }

    public void ShowMainMenu()
    {
        EnsureMainMenu();
        IsInMainMenu = true;
        CourseIsRunning = false;
        CourseIsComplete = false;
        IsOutOfLives = false;
        isChangingLevel = false;
        pendingLevelStartTeleportIndex = -1;
        pendingLevelStartTeleportUntil = 0f;
        SetPanel(mainMenuPanel, true);
        SetPanel(hudPanel, false);
        SetPanel(instructionsPanel, false);
        SetPanel(completionPanel, false);
        SetPanel(outOfLivesPanel, false);
        SetPanel(settingsPanel, false);
        SetPanel(levelsPanel, false);
        SetPanel(skinPanel, false);
        Time.timeScale = 0f;
        ForceCursorUnlocked();
    }

    public void ShowOutOfLivesPopup()
    {
        EnsureOutOfLivesPopup();
        IsOutOfLives = true;
        IsInMainMenu = false;
        CourseIsRunning = false;
        CourseIsComplete = false;

        if (timer != null)
        {
            timer.StopTimer();
        }

        SetPanel(mainMenuPanel, false);
        SetPanel(completionPanel, false);
        SetPanel(settingsPanel, false);
        SetPanel(levelsPanel, false);
        SetPanel(skinPanel, false);
        SetPanel(instructionsPanel, false);
        SetPanel(hudPanel, true);
        SetPanel(outOfLivesPanel, true);
        Time.timeScale = 0f;
        ForceCursorUnlocked();
    }

    public void ReturnToMainMenu()
    {
        CacheReferences();
        selectedStartLevelIndex = 0;
        ResetLivesToFull();
        RefreshHudText();
        ShowMainMenu();
    }

    public void OpenSettings()
    {
        EnsureMainMenu();
        SetPanel(settingsPanel, true);
        SetPanel(levelsPanel, false);
        SetPanel(skinPanel, false);
        RefreshSettingsLabels();
    }

    public void CloseSettings()
    {
        SetPanel(settingsPanel, false);
    }

    public void OpenLevels()
    {
        EnsureMainMenu();
        SetPanel(levelsPanel, true);
        SetPanel(settingsPanel, false);
        SetPanel(skinPanel, false);
    }

    public void OpenSkin()
    {
        EnsureMainMenu();
        SetPanel(skinPanel, true);
        SetPanel(settingsPanel, false);
        SetPanel(levelsPanel, false);
    }

    public void RestartLevel()
    {
        RestartCurrentLevel();
    }

    public void RestartCurrentLevel()
    {
        CacheReferences();
        isChangingLevel = false;
        pendingLevelStartTeleportIndex = -1;
        pendingLevelStartTeleportUntil = 0f;
        suppressLifeLossUntil = Mathf.Max(suppressLifeLossUntil, Time.unscaledTime + 2.5f);
        ResetLivesToFull();
        RefreshHudText();

        IsInMainMenu = false;
        CourseIsRunning = false;
        CourseIsComplete = false;
        IsOutOfLives = false;
        Time.timeScale = 1f;
        SetPanel(completionPanel, false);
        SetPanel(outOfLivesPanel, false);
        SetPanel(mainMenuPanel, false);
        SetPanel(settingsPanel, false);
        SetPanel(levelsPanel, false);
        SetPanel(skinPanel, false);
        SetPanel(hudPanel, true);
        SetPanel(instructionsPanel, true);
        SetCursorLocked(true);
        PrepareLevel(CurrentLevelIndex, false);
        BeginLevelStartTeleport(CurrentLevelIndex, 2.5f);
        ResetLivesToFull();
        RefreshHudText();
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
        RefreshSettingsLabels();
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

        RefreshSettingsLabels();
    }

    public void SetGraphicsQuality(int qualityIndex)
    {
        if (QualitySettings.names.Length == 0)
        {
            return;
        }

        int clampedIndex = Mathf.Clamp(qualityIndex, 0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(clampedIndex, true);
        PlayerPrefs.SetInt("GraphicsQuality", clampedIndex);
        RefreshSettingsLabels();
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

        if (bodyAnimator == null && player != null)
        {
            bodyAnimator = player.GetComponent<FirstPersonBodyAnimator>();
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
        RuntimeCourseGenerator.EnsureMinimumLevels(TotalLevels);
        DiscoverLevelStartPointsIfNeeded();
    }

    private void DiscoverLevelStartPointsIfNeeded()
    {
        int desiredLevelCount = Mathf.Max(1, totalLevels);
        if (levelStartPoints != null)
        {
            desiredLevelCount = Mathf.Max(desiredLevelCount, levelStartPoints.Length);
        }

        Transform[] starts = new Transform[desiredLevelCount];
        for (int i = 0; i < starts.Length; i++)
        {
            Transform assignedStart = levelStartPoints != null && i < levelStartPoints.Length ? levelStartPoints[i] : null;
            starts[i] = assignedStart != null
                ? assignedStart
                : FindOrCreateLevelStart(GetLevelStartName(i + 1), i == 0 ? "Start Spawn Point" : null, GetFallbackLevelStartPosition(i));
        }

        levelStartPoints = starts;
        totalLevels = Mathf.Max(totalLevels, starts.Length);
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

    private static string GetLevelStartName(int levelNumber)
    {
        return levelNumber <= 1 ? "Level 1 Start Spawn Point" : $"Level {levelNumber} Start Spawn Point";
    }

    private static Vector3 GetFallbackLevelStartPosition(int levelIndex)
    {
        return new Vector3(80f * Mathf.Max(0, levelIndex), 1.1f, -2.4f);
    }

    private void PrepareLevel(int levelIndex, bool teleportPlayer)
    {
        CacheReferences();
        CurrentLevelIndex = Mathf.Clamp(levelIndex, 0, TotalLevels - 1);
        ResetLivesToFull();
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
                BeginLevelStartTeleport(CurrentLevelIndex, 1.25f);
            }
        }

        ResetLevelTriggers();
        RefreshHudText();
    }

    private Transform GetCurrentLevelStart()
    {
        return GetLevelStart(CurrentLevelIndex);
    }

    private Transform GetLevelStart(int levelIndex)
    {
        int safeLevelIndex = Mathf.Clamp(levelIndex, 0, TotalLevels - 1);
        if (levelStartPoints == null || levelStartPoints.Length == 0 || safeLevelIndex >= levelStartPoints.Length || levelStartPoints[safeLevelIndex] == null)
        {
            DiscoverLevelStartPointsIfNeeded();
        }

        if (levelStartPoints == null || levelStartPoints.Length == 0)
        {
            return FindOrCreateLevelStart(GetLevelStartName(safeLevelIndex + 1), safeLevelIndex == 0 ? "Start Spawn Point" : null, GetFallbackLevelStartPosition(safeLevelIndex));
        }

        int index = Mathf.Clamp(safeLevelIndex, 0, levelStartPoints.Length - 1);
        if (levelStartPoints[index] == null)
        {
            levelStartPoints[index] = FindOrCreateLevelStart(GetLevelStartName(index + 1), index == 0 ? "Start Spawn Point" : null, GetFallbackLevelStartPosition(index));
        }

        return levelStartPoints[index];
    }

    public void TeleportToCurrentLevelStart()
    {
        BeginLevelStartTeleport(CurrentLevelIndex, 2.5f);
    }

    public void LoadNextLevel()
    {
        NextLevel();
    }

    private void ForcePlayerToLevelStart(int levelIndex, float respawnSuppressSeconds)
    {
        suppressLifeLossUntil = Mathf.Max(suppressLifeLossUntil, Time.unscaledTime + respawnSuppressSeconds);
        Transform levelStart = GetLevelStart(levelIndex);
        if (levelStart == null)
        {
            return;
        }

        float respawnCooldownSuppressSeconds = Mathf.Min(Mathf.Max(0f, respawnSuppressSeconds), RespawnCooldownDuringTeleportSeconds);

        if (player == null)
        {
            player = FindAnyObjectByType<PlayerMovement>();
        }

        if (respawnManager != null)
        {
            respawnManager.SetLevelStart(levelStart);
            respawnManager.SuppressRespawnForSeconds(respawnCooldownSuppressSeconds);
        }

        if (player != null)
        {
            PlayerParkour parkour = player.GetComponent<PlayerParkour>();
            if (parkour != null)
            {
                parkour.CancelCurrentAction();
            }

            player.SetCurrentPlatform(null);
            player.SetControlBlocked(false);
            player.Teleport(levelStart.position, levelStart.rotation);
            Physics.SyncTransforms();
        }

        if (cameraController == null && Camera.main != null)
        {
            cameraController = Camera.main.GetComponent<FirstPersonCamera>();
        }

        if (cameraController != null && player != null)
        {
            cameraController.SetTarget(player.transform, player);
            cameraController.SnapToTargetPositionAndRotation();
        }

        FirstPersonCamera[] cameras = FindObjectsByType<FirstPersonCamera>(FindObjectsInactive.Exclude);
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i] == null || cameras[i] == cameraController || player == null)
            {
                continue;
            }

            cameras[i].SetTarget(player.transform, player);
            cameras[i].SnapToTargetPositionAndRotation();
        }

        if (respawnManager != null)
        {
            respawnManager.SuppressRespawnForSeconds(respawnCooldownSuppressSeconds);
        }
    }

    private void BeginLevelStartTeleport(int levelIndex, float respawnSuppressSeconds)
    {
        int safeLevelIndex = Mathf.Clamp(levelIndex, 0, TotalLevels - 1);
        pendingLevelStartTeleportIndex = safeLevelIndex;
        pendingLevelStartTeleportUntil = Time.unscaledTime + LevelStartTeleportRepeatSeconds;
        ForcePlayerToLevelStart(safeLevelIndex, respawnSuppressSeconds);
        ResetLivesToFull();
        RefreshHudText();
    }

    private void ProcessPendingLevelStartTeleport()
    {
        if (pendingLevelStartTeleportIndex < 0)
        {
            return;
        }

        if (Time.unscaledTime > pendingLevelStartTeleportUntil)
        {
            pendingLevelStartTeleportIndex = -1;
            isChangingLevel = false;
            ResetLivesToFull();
            RefreshHudText();
            return;
        }

        ForcePlayerToLevelStart(pendingLevelStartTeleportIndex, Mathf.Max(0.2f, pendingLevelStartTeleportUntil - Time.unscaledTime));
        ResetLivesToFull();
        RefreshHudText();
    }

    private void ResetLivesToFull()
    {
        LivesRemaining = Mathf.Max(1, maxLivesPerLevel);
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

    private void EnsureMainMenu()
    {
        Canvas canvas = GetOrCreateRuntimeCanvas();
        EnsureEventSystem();

        if (mainMenuPanel == null)
        {
            GameObject overlay = new GameObject("Fantastic Parkour Main Menu", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvas.transform, false);
            StretchToParent(overlay.GetComponent<RectTransform>());
            overlay.GetComponent<Image>().color = new Color(0.025f, 0.03f, 0.036f, 0.98f);
            mainMenuPanel = overlay;

            CreateAccentBlock(overlay.transform, "Top Accent", new Vector2(0f, 526f), new Vector2(1920f, 6f), new Color(0.1f, 0.62f, 1f, 0.95f));
            CreateAccentBlock(overlay.transform, "Bottom Accent", new Vector2(0f, -526f), new Vector2(1920f, 6f), new Color(1f, 0.78f, 0.18f, 0.9f));

            GameObject menuCard = CreateMenuPanel(overlay.transform, "Main Menu Card", new Vector2(-420f, 0f), new Vector2(540f, 670f), new Color(0.055f, 0.065f, 0.075f, 0.96f));
            CreateAccentBlock(menuCard.transform, "Title Accent", new Vector2(-236f, 220f), new Vector2(8f, 150f), new Color(0.1f, 0.62f, 1f, 1f));
            TMP_Text title = CreatePopupText(menuCard.transform, "Title", gameTitle, 58f, FontStyles.Bold, new Vector2(15f, 230f), new Vector2(450f, 135f));
            title.alignment = TextAlignmentOptions.Left;
            TMP_Text subtitle = CreatePopupText(menuCard.transform, "Subtitle", "First-person speed course", 24f, FontStyles.Normal, new Vector2(15f, 138f), new Vector2(450f, 44f));
            subtitle.alignment = TextAlignmentOptions.Left;

            CreateMenuButton(menuCard.transform, "Play Button", "Play", new Vector2(0f, 45f), Play);
            CreateMenuButton(menuCard.transform, "Levels Button", "Levels", new Vector2(0f, -30f), OpenLevels);
            CreateMenuButton(menuCard.transform, "Skin Button", "Skin", new Vector2(0f, -105f), OpenSkin);
            CreateMenuButton(menuCard.transform, "Settings Button", "Settings", new Vector2(0f, -180f), OpenSettings);
            CreateMenuButton(menuCard.transform, "Quit Button", "Quit", new Vector2(0f, -270f), QuitGame);

            GameObject infoCard = CreateMenuPanel(overlay.transform, "Course Info Card", new Vector2(280f, 0f), new Vector2(700f, 670f), new Color(0.045f, 0.055f, 0.064f, 0.92f));
            CreatePopupText(infoCard.transform, "Run Label", "Fantastic Parkour", 34f, FontStyles.Bold, new Vector2(0f, 250f), new Vector2(560f, 60f));
            CreateAccentBlock(infoCard.transform, "Preview Strip A", new Vector2(-150f, 120f), new Vector2(280f, 22f), new Color(0.1f, 0.62f, 1f, 0.92f));
            CreateAccentBlock(infoCard.transform, "Preview Strip B", new Vector2(120f, 56f), new Vector2(320f, 22f), new Color(1f, 0.78f, 0.18f, 0.9f));
            CreateAccentBlock(infoCard.transform, "Preview Strip C", new Vector2(-40f, -8f), new Vector2(420f, 22f), new Color(0.2f, 0.9f, 0.46f, 0.85f));
            CreateMenuStat(infoCard.transform, "Levels", "3", new Vector2(-205f, -145f));
            CreateMenuStat(infoCard.transform, "Lives", "3", new Vector2(0f, -145f));
            CreateMenuStat(infoCard.transform, "Timer", "Best", new Vector2(205f, -145f));
            TMP_Text hint = CreatePopupText(infoCard.transform, "Menu Hint", "Choose a mode on the left", 22f, FontStyles.Normal, new Vector2(0f, -270f), new Vector2(560f, 44f));
            hint.color = new Color(0.82f, 0.9f, 1f, 1f);
            mainMenuPanel.SetActive(false);
        }

        if (settingsPanel == null)
        {
            settingsPanel = CreateMenuSubPanel(mainMenuPanel.transform, "Settings Panel", "Settings");
            volumeValueText = CreateMenuValueRow(settingsPanel.transform, "Volume", new Vector2(0f, 80f), () => AdjustVolume(-0.1f), () => AdjustVolume(0.1f));
            sensitivityValueText = CreateMenuValueRow(settingsPanel.transform, "Mouse", new Vector2(0f, 5f), () => AdjustMouseSensitivity(-0.2f), () => AdjustMouseSensitivity(0.2f));
            graphicsValueText = CreateMenuValueRow(settingsPanel.transform, "Graphics", new Vector2(0f, -70f), () => AdjustGraphicsQuality(-1), () => AdjustGraphicsQuality(1));
            settingsPanel.SetActive(false);
        }

        if (levelsPanel == null)
        {
            levelsPanel = CreateMenuSubPanel(mainMenuPanel.transform, "Levels Panel", "Levels");
            for (int i = 0; i < TotalLevels; i++)
            {
                int levelNumber = i + 1;
                CreateMenuButton(levelsPanel.transform, $"Level {levelNumber} Button", $"Level {levelNumber}", new Vector2(0f, 85f - i * 70f), () => StartLevel(levelNumber));
            }

            levelsPanel.SetActive(false);
        }

        if (skinPanel == null)
        {
            skinPanel = CreateMenuSubPanel(mainMenuPanel.transform, "Skin Panel", "Skin");
            CreateMenuButton(skinPanel.transform, "Default Skin Button", "Default", new Vector2(0f, 85f), () => ApplySkinPreset(0));
            CreateMenuButton(skinPanel.transform, "Blue Skin Button", "Blue", new Vector2(0f, 15f), () => ApplySkinPreset(1));
            CreateMenuButton(skinPanel.transform, "Red Skin Button", "Red", new Vector2(0f, -55f), () => ApplySkinPreset(2));
            CreateMenuButton(skinPanel.transform, "Gold Skin Button", "Gold", new Vector2(0f, -125f), () => ApplySkinPreset(3));
            skinPanel.SetActive(false);
        }

        RefreshSettingsLabels();
    }

    private void AdjustVolume(float delta)
    {
        SetVolume(AudioListener.volume + delta);
    }

    private void AdjustMouseSensitivity(float delta)
    {
        float currentValue = cameraController != null
            ? cameraController.MouseSensitivity
            : PlayerPrefs.GetFloat("MouseSensitivity", 2.2f);
        SetMouseSensitivity(currentValue + delta);
    }

    private void AdjustGraphicsQuality(int delta)
    {
        SetGraphicsQuality(QualitySettings.GetQualityLevel() + delta);
    }

    private void RefreshSettingsLabels()
    {
        if (volumeValueText != null)
        {
            volumeValueText.text = $"{Mathf.RoundToInt(AudioListener.volume * 100f)}%";
        }

        if (sensitivityValueText != null)
        {
            float sensitivity = cameraController != null
                ? cameraController.MouseSensitivity
                : PlayerPrefs.GetFloat("MouseSensitivity", 2.2f);
            sensitivityValueText.text = sensitivity.ToString("0.0");
        }

        if (graphicsValueText != null)
        {
            if (QualitySettings.names.Length > 0)
            {
                int qualityIndex = Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, QualitySettings.names.Length - 1);
                graphicsValueText.text = QualitySettings.names[qualityIndex];
            }
            else
            {
                graphicsValueText.text = "Default";
            }
        }
    }

    private void ApplySkinPreset(int preset)
    {
        if (bodyAnimator == null && player != null)
        {
            bodyAnimator = player.GetComponent<FirstPersonBodyAnimator>();
        }

        if (bodyAnimator == null)
        {
            return;
        }

        switch (preset)
        {
            case 1:
                bodyAnimator.ApplyRuntimeColors(new Color(0.82f, 0.66f, 0.5f), new Color(0.05f, 0.32f, 0.82f), new Color(0.03f, 0.04f, 0.07f));
                break;
            case 2:
                bodyAnimator.ApplyRuntimeColors(new Color(0.9f, 0.65f, 0.52f), new Color(0.72f, 0.08f, 0.1f), new Color(0.04f, 0.04f, 0.04f));
                break;
            case 3:
                bodyAnimator.ApplyRuntimeColors(new Color(0.92f, 0.72f, 0.55f), new Color(0.9f, 0.62f, 0.12f), new Color(0.08f, 0.06f, 0.02f));
                break;
            default:
                bodyAnimator.ApplyRuntimeColors(new Color(0.92f, 0.72f, 0.55f), new Color(0.1f, 0.2f, 0.28f), new Color(0.04f, 0.05f, 0.06f));
                break;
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

    private void ForceCursorUnlocked()
    {
        if (cameraController != null)
        {
            cameraController.SetCursorLocked(false);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private static void SetPanel(GameObject panel, bool visible)
    {
        if (panel != null)
        {
            panel.SetActive(visible);
        }
    }

    private void EnsureOutOfLivesPopup()
    {
        if (outOfLivesPanel != null)
        {
            return;
        }

        Canvas canvas = GetOrCreateRuntimeCanvas();
        EnsureEventSystem();

        GameObject overlay = new GameObject("Out Of Lives Popup", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(canvas.transform, false);
        StretchToParent(overlay.GetComponent<RectTransform>());

        Image overlayImage = overlay.GetComponent<Image>();
        overlayImage.color = new Color(0f, 0f, 0f, 0.68f);

        GameObject popup = CreateMenuPanel(overlay.transform, "Out Of Lives Box", Vector2.zero, new Vector2(680f, 360f), new Color(0.07f, 0.08f, 0.095f, 0.98f));
        CreateAccentBlock(popup.transform, "Warning Accent", new Vector2(0f, 156f), new Vector2(680f, 8f), new Color(1f, 0.34f, 0.18f, 1f));
        TMP_Text message = CreatePopupText(popup.transform, "Out Of Lives Message", "You are out of lives.", 38f, FontStyles.Bold, new Vector2(0f, 78f), new Vector2(560f, 72f));
        message.color = new Color(1f, 0.92f, 0.86f, 1f);
        TMP_Text hint = CreatePopupText(popup.transform, "Out Of Lives Hint", "Restart this level or return to the main menu.", 22f, FontStyles.Normal, new Vector2(0f, 22f), new Vector2(560f, 42f));
        hint.color = new Color(0.78f, 0.84f, 0.92f, 1f);

        Button restartButton = CreatePopupButton(popup.transform, "Out Of Lives Restart Button", "Restart", new Vector2(-120f, -98f));
        restartButton.onClick.AddListener(RestartLevel);

        Button quitButton = CreatePopupButton(popup.transform, "Out Of Lives Quit Button", "Quit", new Vector2(120f, -98f));
        TMP_Text quitLabel = quitButton.GetComponentInChildren<TMP_Text>();
        if (quitLabel != null)
        {
            quitLabel.text = "Main Menu";
        }

        quitButton.onClick.AddListener(ReturnToMainMenu);

        outOfLivesPanel = overlay;
        outOfLivesPanel.SetActive(false);
    }

    private void EnsureCompletionPopup()
    {
        if (completionPanel != null && completionMessageText != null && nextLevelButton != null)
        {
            WireCompletionButton(nextLevelButton, LoadNextLevel);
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
        nextLevelButton.onClick.AddListener(LoadNextLevel);
        nextLevelButtonText = nextLevelButton.GetComponentInChildren<TMP_Text>();

        Button restartButton = CreatePopupButton(popup.transform, "Restart Button", "Restart", new Vector2(0f, -145f));
        restartButton.onClick.AddListener(RestartLevel);

        Button quitButton = CreatePopupButton(popup.transform, "Quit Button", "Quit", new Vector2(210f, -145f));
        quitButton.onClick.AddListener(QuitGame);

        completionPanel = overlay;
        completionPanel.SetActive(false);
    }

    private static void WireCompletionButton(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null || action == null)
        {
            return;
        }

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(action);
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
            if (canvas.GetComponent<GraphicRaycaster>() == null)
            {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }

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

    private static GameObject CreateMenuPanel(Transform parent, string objectName, Vector2 position, Vector2 size, Color color)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);

        RectTransform rectTransform = panel.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.sizeDelta = size;
        rectTransform.anchoredPosition = position;

        Image image = panel.GetComponent<Image>();
        image.color = color;
        return panel;
    }

    private static void CreateAccentBlock(Transform parent, string objectName, Vector2 position, Vector2 size, Color color)
    {
        GameObject block = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        block.transform.SetParent(parent, false);

        RectTransform rectTransform = block.GetComponent<RectTransform>();
        rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
        rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.sizeDelta = size;
        rectTransform.anchoredPosition = position;

        Image image = block.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
    }

    private static void CreateMenuStat(Transform parent, string labelText, string valueText, Vector2 position)
    {
        GameObject stat = CreateMenuPanel(parent, $"{labelText} Stat", position, new Vector2(170f, 100f), new Color(0.08f, 0.095f, 0.11f, 0.95f));
        TMP_Text value = CreatePopupText(stat.transform, "Value", valueText, 32f, FontStyles.Bold, new Vector2(0f, 18f), new Vector2(130f, 42f));
        value.color = new Color(1f, 0.84f, 0.28f, 1f);
        TMP_Text label = CreatePopupText(stat.transform, "Label", labelText, 18f, FontStyles.Normal, new Vector2(0f, -26f), new Vector2(130f, 32f));
        label.color = new Color(0.76f, 0.84f, 0.92f, 1f);
    }

    private static GameObject CreateMenuSubPanel(Transform parent, string objectName, string title)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);

        RectTransform panelRect = panel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.sizeDelta = new Vector2(620f, 500f);
        panelRect.anchoredPosition = new Vector2(280f, -10f);

        Image image = panel.GetComponent<Image>();
        image.color = new Color(0.065f, 0.078f, 0.092f, 0.97f);

        CreatePopupText(panel.transform, $"{title} Title", title, 36f, FontStyles.Bold, new Vector2(0f, 195f), new Vector2(500f, 58f));
        return panel;
    }

    private static TMP_Text CreateMenuValueRow(Transform parent, string labelText, Vector2 position, Action decreaseAction, Action increaseAction)
    {
        GameObject row = new GameObject($"{labelText} Row", typeof(RectTransform));
        row.transform.SetParent(parent, false);

        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0.5f, 0.5f);
        rowRect.anchorMax = new Vector2(0.5f, 0.5f);
        rowRect.pivot = new Vector2(0.5f, 0.5f);
        rowRect.sizeDelta = new Vector2(450f, 58f);
        rowRect.anchoredPosition = position;

        CreatePopupText(row.transform, "Label", labelText, 22f, FontStyles.Bold, new Vector2(-145f, 0f), new Vector2(170f, 44f));
        TMP_Text valueText = CreatePopupText(row.transform, "Value", "", 22f, FontStyles.Normal, new Vector2(40f, 0f), new Vector2(120f, 44f));
        CreateSmallButton(row.transform, "Decrease", "-", new Vector2(135f, 0f), decreaseAction);
        CreateSmallButton(row.transform, "Increase", "+", new Vector2(195f, 0f), increaseAction);
        return valueText;
    }

    private static Button CreateMenuButton(Transform parent, string objectName, string labelText, Vector2 position, Action action)
    {
        Button button = CreateSizedButton(parent, objectName, labelText, position, new Vector2(320f, 62f), new Color(0.1f, 0.52f, 0.95f, 1f), 24f);
        if (action != null)
        {
            button.onClick.AddListener(() => action());
        }

        return button;
    }

    private static Button CreateSmallButton(Transform parent, string objectName, string labelText, Vector2 position, Action action)
    {
        Button button = CreateSizedButton(parent, objectName, labelText, position, new Vector2(44f, 40f), new Color(0.18f, 0.22f, 0.26f, 1f), 24f);
        if (action != null)
        {
            button.onClick.AddListener(() => action());
        }

        return button;
    }

    private static Button CreateSizedButton(Transform parent, string objectName, string labelText, Vector2 position, Vector2 size, Color color, float fontSize)
    {
        GameObject buttonObject = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
        buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
        buttonRect.pivot = new Vector2(0.5f, 0.5f);
        buttonRect.sizeDelta = size;
        buttonRect.anchoredPosition = position;

        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.color = color;

        Button button = buttonObject.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
        colors.pressedColor = Color.Lerp(color, Color.black, 0.18f);
        colors.selectedColor = Color.Lerp(color, Color.white, 0.12f);
        colors.disabledColor = new Color(0.18f, 0.2f, 0.22f, 0.55f);
        colors.colorMultiplier = 1f;
        button.colors = colors;

        TMP_Text label = CreatePopupText(buttonObject.transform, "Label", labelText, fontSize, FontStyles.Bold, Vector2.zero, size - new Vector2(12f, 8f));
        label.raycastTarget = false;

        return button;
    }

    private static void StretchToParent(RectTransform rectTransform)
    {
        rectTransform.anchorMin = Vector2.zero;
        rectTransform.anchorMax = Vector2.one;
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = FindAnyObjectByType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem", typeof(EventSystem));
            eventSystem = eventSystemObject.GetComponent<EventSystem>();
        }

#if ENABLE_INPUT_SYSTEM
        StandaloneInputModule oldInputModule = eventSystem.GetComponent<StandaloneInputModule>();
        if (oldInputModule != null)
        {
            oldInputModule.enabled = false;
        }

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
        {
            inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        }

        if (inputModule.actionsAsset == null)
        {
            inputModule.AssignDefaultActions();
        }

        inputModule.cursorLockBehavior = InputSystemUIInputModule.CursorLockBehavior.ScreenCenter;
#else
        if (eventSystem.GetComponent<StandaloneInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        }
#endif
    }
}
