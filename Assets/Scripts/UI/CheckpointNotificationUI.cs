using System.Collections;
using TMPro;
using UnityEngine;

[DisallowMultipleComponent]
public class CheckpointNotificationUI : MonoBehaviour
{
    [SerializeField] private RespawnManager respawnManager;
    [SerializeField] private TMP_Text notificationText;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private float visibleDuration = 1.4f;
    [SerializeField] private float fadeDuration = 0.25f;

    private Coroutine notificationRoutine;

    private void Reset()
    {
        notificationText = GetComponentInChildren<TMP_Text>();
        canvasGroup = GetComponent<CanvasGroup>();
    }

    private void OnEnable()
    {
        if (respawnManager == null)
        {
            respawnManager = RespawnManager.Instance;
        }

        if (respawnManager != null)
        {
            respawnManager.CheckpointReached += ShowCheckpoint;
        }

        SetAlpha(0f);
    }

    private void OnDisable()
    {
        if (respawnManager != null)
        {
            respawnManager.CheckpointReached -= ShowCheckpoint;
        }
    }

    private void ShowCheckpoint(Checkpoint checkpoint)
    {
        if (notificationRoutine != null)
        {
            StopCoroutine(notificationRoutine);
        }

        notificationRoutine = StartCoroutine(NotificationRoutine(checkpoint));
    }

    private IEnumerator NotificationRoutine(Checkpoint checkpoint)
    {
        if (notificationText != null)
        {
            notificationText.text = $"{checkpoint.CheckpointName} reached";
        }

        SetAlpha(1f);
        yield return new WaitForSeconds(visibleDuration);

        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            SetAlpha(1f - Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }

        SetAlpha(0f);
        notificationRoutine = null;
    }

    private void SetAlpha(float value)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = value;
        }

        if (notificationText != null)
        {
            Color color = notificationText.color;
            color.a = value;
            notificationText.color = color;
        }
    }
}
