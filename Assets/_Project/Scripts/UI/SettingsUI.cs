// ============================================================================
// SettingsUI.cs — Giao diện cài đặt (M10)
// ============================================================================

using UnityEngine;
using UnityEngine.UI;
using DeadlineRush.Core;

namespace DeadlineRush.UI
{
    /// <summary>
    /// Giao diện cài đặt: Âm lượng nhạc, Âm lượng hiệu ứng, Độ sáng.
    /// Dữ liệu lưu vĩnh viễn trong MemoryData.
    /// </summary>
    public class SettingsUI : MonoBehaviour
    {
        public static SettingsUI Instance { get; private set; }

        [Header("Panel")]
        [SerializeField] private GameObject settingsPanel;

        [Header("Sliders")]
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private Slider brightnessSlider;

        [Header("Buttons")]
        [SerializeField] private Button backButton;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (settingsPanel != null) settingsPanel.SetActive(false);

            if (musicVolumeSlider != null) musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
            if (sfxVolumeSlider != null) sfxVolumeSlider.onValueChanged.AddListener(OnSfxVolumeChanged);
            if (brightnessSlider != null) brightnessSlider.onValueChanged.AddListener(OnBrightnessChanged);
            if (backButton != null) backButton.onClick.AddListener(Close);
        }

        public void Open()
        {
            if (Instance == null) Instance = this;

            if (settingsPanel != null)
            {
                settingsPanel.SetActive(true);
                settingsPanel.transform.SetAsLastSibling();
            }
            else
            {
                Debug.LogWarning("[SettingsUI] settingsPanel reference is missing.");
            }

            var mem = GameManager.Instance != null ? GameManager.Instance.Memory : null;
            if (mem != null)
            {
                if (musicVolumeSlider != null) musicVolumeSlider.value = mem.musicVolume;
                if (sfxVolumeSlider != null) sfxVolumeSlider.value = mem.sfxVolume;
                if (brightnessSlider != null) brightnessSlider.value = mem.brightness;
            }
        }

        public void Close()
        {
            var mem = GameManager.Instance != null ? GameManager.Instance.Memory : null;
            if (mem != null)
            {
                SaveService.Save(mem);
                Debug.Log("[SettingsUI] Settings saved to disk.");
            }

            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void OnMusicVolumeChanged(float val)
        {
            var mem = GameManager.Instance != null ? GameManager.Instance.Memory : null;
            if (mem != null) mem.musicVolume = val;
        }

        private void OnSfxVolumeChanged(float val)
        {
            var mem = GameManager.Instance != null ? GameManager.Instance.Memory : null;
            if (mem != null) mem.sfxVolume = val;
        }

        private void OnBrightnessChanged(float val)
        {
            var mem = GameManager.Instance != null ? GameManager.Instance.Memory : null;
            if (mem != null) mem.brightness = val;
        }
    }
}
