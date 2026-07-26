using TMPro;
using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public class SettingsMenu : MonoBehaviour
{
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private Slider mouseSensitivitySlider;
    [SerializeField] private TMP_Dropdown graphicsDropdown;
    [SerializeField] private FirstPersonCamera cameraController;

    private void Start()
    {
        float volume = PlayerPrefs.GetFloat("MasterVolume", AudioListener.volume);
        AudioListener.volume = Mathf.Clamp01(volume);

        if (volumeSlider != null)
        {
            volumeSlider.SetValueWithoutNotify(AudioListener.volume);
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (mouseSensitivitySlider != null)
        {
            float sensitivity = PlayerPrefs.GetFloat("MouseSensitivity", cameraController != null ? cameraController.MouseSensitivity : 2.2f);
            mouseSensitivitySlider.SetValueWithoutNotify(sensitivity);
            mouseSensitivitySlider.onValueChanged.AddListener(SetMouseSensitivity);
        }

        if (graphicsDropdown != null)
        {
            graphicsDropdown.ClearOptions();
            graphicsDropdown.AddOptions(new System.Collections.Generic.List<string>(QualitySettings.names));
            int selectedQuality = PlayerPrefs.GetInt("GraphicsQuality", QualitySettings.GetQualityLevel());
            selectedQuality = Mathf.Clamp(selectedQuality, 0, QualitySettings.names.Length - 1);
            graphicsDropdown.SetValueWithoutNotify(selectedQuality);
            graphicsDropdown.onValueChanged.AddListener(SetGraphicsQuality);
        }
    }

    private void OnDestroy()
    {
        if (volumeSlider != null)
        {
            volumeSlider.onValueChanged.RemoveListener(SetVolume);
        }

        if (mouseSensitivitySlider != null)
        {
            mouseSensitivitySlider.onValueChanged.RemoveListener(SetMouseSensitivity);
        }

        if (graphicsDropdown != null)
        {
            graphicsDropdown.onValueChanged.RemoveListener(SetGraphicsQuality);
        }
    }

    public void SetVolume(float value)
    {
        AudioListener.volume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat("MasterVolume", AudioListener.volume);
    }

    public void SetMouseSensitivity(float value)
    {
        value = Mathf.Max(0.05f, value);

        if (cameraController != null)
        {
            cameraController.MouseSensitivity = value;
        }
        else
        {
            PlayerPrefs.SetFloat("MouseSensitivity", value);
        }
    }

    public void SetGraphicsQuality(int qualityIndex)
    {
        int clampedIndex = Mathf.Clamp(qualityIndex, 0, QualitySettings.names.Length - 1);
        QualitySettings.SetQualityLevel(clampedIndex, true);
        PlayerPrefs.SetInt("GraphicsQuality", clampedIndex);
    }
}
