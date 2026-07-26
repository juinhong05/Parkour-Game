using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class GameTimer : MonoBehaviour
{
    private const string BestTimePrefix = "ParkourBestTime_";

    [Header("UI")]
    [SerializeField] private TMP_Text timerText;
    [SerializeField] private TMP_Text bestTimeText;

    [Header("Behaviour")]
    [SerializeField] private bool startAutomatically;
    [SerializeField] private string customBestTimeKey;

    public static GameTimer Instance { get; private set; }
    public event Action TimerStarted;
    public event Action TimerStopped;
    public event Action<float, bool> TimerCompleted;

    public float CurrentTime { get; private set; }
    public bool IsRunning { get; private set; }
    public bool HasStarted { get; private set; }
    public float BestTime => PlayerPrefs.GetFloat(BestTimeKey, -1f);

    private string BestTimeKey
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(customBestTimeKey))
            {
                return customBestTimeKey;
            }

            return BestTimePrefix + SceneManager.GetActiveScene().name;
        }
    }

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
        if (startAutomatically)
        {
            StartTimer(true);
        }

        RefreshUI();
    }

    private void Update()
    {
        if (!IsRunning)
        {
            return;
        }

        CurrentTime += Time.deltaTime;
        RefreshUI();
    }

    public void StartTimer(bool resetTime = false)
    {
        if (resetTime)
        {
            CurrentTime = 0f;
        }

        HasStarted = true;
        IsRunning = true;
        TimerStarted?.Invoke();
        RefreshUI();
    }

    public void StopTimer()
    {
        if (!IsRunning)
        {
            return;
        }

        IsRunning = false;
        TimerStopped?.Invoke();
        RefreshUI();
    }

    public void ResetTimer()
    {
        CurrentTime = 0f;
        IsRunning = false;
        HasStarted = false;
        RefreshUI();
    }

    public void SetCustomBestTimeKey(string bestTimeKey)
    {
        customBestTimeKey = bestTimeKey;
        RefreshUI();
    }

    public float CompleteTimer()
    {
        IsRunning = false;
        HasStarted = true;

        float previousBest = BestTime;
        bool newBest = previousBest < 0f || CurrentTime < previousBest;
        if (newBest)
        {
            PlayerPrefs.SetFloat(BestTimeKey, CurrentTime);
            PlayerPrefs.Save();
        }

        TimerCompleted?.Invoke(CurrentTime, newBest);
        RefreshUI();
        return CurrentTime;
    }

    public static string FormatTime(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);
        TimeSpan time = TimeSpan.FromSeconds(seconds);

        if (time.TotalHours >= 1d)
        {
            return $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}.{time.Milliseconds / 10:00}";
        }

        return $"{time.Minutes:00}:{time.Seconds:00}.{time.Milliseconds / 10:00}";
    }

    private void RefreshUI()
    {
        if (timerText != null)
        {
            timerText.text = FormatTime(CurrentTime);
        }

        if (bestTimeText != null)
        {
            bestTimeText.text = BestTime >= 0f ? $"Best {FormatTime(BestTime)}" : "Best --:--.--";
        }
    }
}
