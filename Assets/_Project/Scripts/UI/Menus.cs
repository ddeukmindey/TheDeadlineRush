// ============================================================================
// Menus.cs — Hệ thống Menu chính, Cài đặt, Tạm dừng và Màn hình Kết thúc (M10)
// MainMenuUI (TUYỆT ĐỐI KHÔNG CÓ NÚT CONTINUE), SettingsUI, PauseMenuUI, EndingUI
// ============================================================================

using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using DeadlineRush.Core;

namespace DeadlineRush.UI
{
    // ─── 1. MainMenuUI ────────────────────────────────────────────────────────
    /// <summary>
    /// Giao diện Menu chính.
    /// QUY TẮC BẮT BUỘC: Tuyệt đối không tạo nút Continue / Checkpoint.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        public static MainMenuUI Instance { get; private set; }

        [Header("Menu Panel")]
        [SerializeField] private GameObject menuPanel;

        [Header("Buttons")]
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button memoryButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button exitButton;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGameClicked);
            if (memoryButton != null) memoryButton.onClick.AddListener(OnMemoryClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (exitButton != null) exitButton.onClick.AddListener(OnExitClicked);
        }

        public void Open()
        {
            if (menuPanel != null) menuPanel.SetActive(true);
        }

        public void Close()
        {
            if (menuPanel != null) menuPanel.SetActive(false);
        }

        public void OnNewGameClicked()
        {
            Debug.Log("[MainMenuUI] New Game clicked. Starting fresh run...");
            Close();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewRun();
            }

            if (SceneManager.GetActiveScene().name != "Game" && Application.CanStreamedLevelBeLoaded("Game"))
            {
                SceneManager.LoadScene("Game");
            }
        }

        public void OnMemoryClicked()
        {
            if (MemoryUI.Instance != null)
            {
                MemoryUI.Instance.OpenMemory();
            }
        }

        public void OnSettingsClicked()
        {
            var settings = SettingsUI.Instance != null
                ? SettingsUI.Instance
                : FindFirstObjectByType<SettingsUI>(FindObjectsInactive.Include);

            if (settings != null)
            {
                settings.Open();
            }
            else
            {
                Debug.LogWarning("[MainMenuUI] SettingsUI not found in scene.");
            }
        }

        public void OnExitClicked()
        {
            Debug.Log("[MainMenuUI] Exit clicked. Quitting application...");
            Application.Quit();
        }
    }

    // ─── 2. SettingsUI ────────────────────────────────────────────────────────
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

    // ─── 3. PauseMenuUI ───────────────────────────────────────────────────────
    /// <summary>
    /// Menu tạm dừng khi bấm Esc trong lúc chơi (thời gian vẫn chạy để giữ áp lực).
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        public static PauseMenuUI Instance { get; private set; }

        [Header("Panel")]
        [SerializeField] private GameObject pausePanel;

        [Header("Buttons")]
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button returnToMenuButton;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (pausePanel != null) pausePanel.SetActive(false);

            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (returnToMenuButton != null) returnToMenuButton.onClick.AddListener(ReturnToMenu);
        }

        private void Update()
        {
            // Bấm Esc để bật/tắt pause menu (nếu không có modal bắt buộc nào đang mở)
            if (UIInputHelper.IsCancelPressed())
            {
                if (UIInputHelper.WasCancelConsumedThisFrame()) return;
                if (UIInputHelper.IsAnyGameplayModalOpen()) return;
                if (EndingUI.Instance != null && EndingUI.Instance.IsOpen) return;
                if (GameManager.Instance != null && GameManager.Instance.CurrentGameState != GameState.Playing) return;

                Toggle();
            }
        }

        public void Toggle()
        {
            if (IsOpen) Resume();
            else Pause();
        }

        public void Pause()
        {
            IsOpen = true;
            if (pausePanel != null) pausePanel.SetActive(true);
            EventBus.RaiseUIModalStateChanged(true);
        }

        public void Resume()
        {
            IsOpen = false;
            if (pausePanel != null) pausePanel.SetActive(false);
            EventBus.RaiseUIModalStateChanged(false);
        }

        private void OpenSettings()
        {
            var settings = SettingsUI.Instance != null
                ? SettingsUI.Instance
                : FindFirstObjectByType<SettingsUI>(FindObjectsInactive.Include);

            if (settings != null)
            {
                settings.Open();
            }
            else
            {
                Debug.LogWarning("[PauseMenuUI] SettingsUI not found in scene.");
            }
        }

        private void ReturnToMenu()
        {
            Resume();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMainMenu();
            }
            if (MainMenuUI.Instance != null)
            {
                MainMenuUI.Instance.Open();
            }
            else if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                SceneManager.LoadScene("MainMenu");
            }
        }
    }

    // ─── 4. EndingUI ──────────────────────────────────────────────────────────
    /// <summary>
    /// Màn hình kết thúc: hiển thị kết cục theo EndingType (True, Secret, Bad, Normal, GameOver).
    /// </summary>
    public class EndingUI : MonoBehaviour
    {
        public static EndingUI Instance { get; private set; }

        [Header("Panel")]
        [SerializeField] private GameObject endingPanel;

        [Header("Texts")]
        [SerializeField] private TextMeshProUGUI endingTitleText;
        [SerializeField] private TextMeshProUGUI endingSubtitleText;
        [SerializeField] private TextMeshProUGUI endingDescriptionText;
        [SerializeField] private TextMeshProUGUI endingDetailsText;

        [Header("Buttons")]
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button returnToMenuButton;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (endingPanel != null) endingPanel.SetActive(false);

            if (playAgainButton != null) playAgainButton.onClick.AddListener(OnPlayAgainClicked);
            if (returnToMenuButton != null) returnToMenuButton.onClick.AddListener(OnReturnToMenuClicked);
        }

        private void OnEnable()
        {
            EventBus.OnGameEnded += HandleGameEnded;
        }

        private void OnDisable()
        {
            EventBus.OnGameEnded -= HandleGameEnded;
        }

        private void HandleGameEnded(EndingType ending)
        {
            ShowEnding(ending);
        }

        public void ShowEnding(EndingType ending)
        {
            IsOpen = true;
            EventBus.RaiseUIModalStateChanged(true);

            if (endingPanel != null) endingPanel.SetActive(true);

            if (endingDescriptionText != null) endingDescriptionText.textWrappingMode = TextWrappingModes.Normal;
            if (endingDetailsText != null) endingDetailsText.textWrappingMode = TextWrappingModes.Normal;

            var data = ContentDataProvider.GetEnding(ending);
            if (data != null)
            {
                if (endingTitleText != null)
                {
                    endingTitleText.text = data.title;
                    endingTitleText.color = GetEndingColor(ending);
                }
                if (endingSubtitleText != null) endingSubtitleText.text = data.subtitle;
                if (endingDescriptionText != null) endingDescriptionText.text = data.description;
                if (endingDetailsText != null) endingDetailsText.text = $"Kết cục: {data.details}";
            }
            else
            {
                if (endingTitleText != null)
                {
                    endingTitleText.text = ending.ToString().ToUpper();
                    endingTitleText.color = GetEndingColor(ending);
                }
                if (endingSubtitleText != null) endingSubtitleText.text = "Trò chơi kết thúc.";
                if (endingDescriptionText != null) endingDescriptionText.text = GetFallbackDescription(ending);
                if (endingDetailsText != null) endingDetailsText.text = "";
            }

            Debug.Log($"[EndingUI] Displayed Ending: {ending}");
        }

        private static string GetFallbackDescription(EndingType ending)
        {
            switch (ending)
            {
                case EndingType.True:
                    return "Bạn đã xóa bản sao dự án và ngắt kết nối, thoát khỏi vòng lặp deadline bất tận.";
                case EndingType.Secret:
                    return "Bạn đã nhận ra bản chất vòng lặp, nhưng vẫn chưa mở được cánh cửa bí mật cuối hành lang.";
                case EndingType.Bad:
                    return "Bạn đã nộp đồ án 100% và vô tình kích hoạt vòng lặp mới, quay trở lại 18:00.";
                case EndingType.GameOver:
                    return "Bạn đã kiệt sức gục ngã trước khi kịp hoàn thành đêm chạy deadline.";
                case EndingType.Normal:
                    return "Thời gian chạm mốc 23:59:59, cổng nộp bài đóng lại và bạn bỏ lỡ deadline trong mơ hồ.";
                default:
                    return "Hành trình của bạn đã khép lại.";
            }
        }

        private Color GetEndingColor(EndingType ending)
        {
            switch (ending)
            {
                case EndingType.True: return Color.cyan;
                case EndingType.Secret: return Color.yellow;
                case EndingType.Bad: return Color.red;
                case EndingType.GameOver: return new Color(0.8f, 0.1f, 0.1f);
                case EndingType.Normal: return Color.white;
                default: return Color.white;
            }
        }

        public void OnPlayAgainClicked()
        {
            if (endingPanel != null) endingPanel.SetActive(false);
            IsOpen = false;
            EventBus.RaiseUIModalStateChanged(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewRun();
            }
        }

        public void OnReturnToMenuClicked()
        {
            if (endingPanel != null) endingPanel.SetActive(false);
            IsOpen = false;
            EventBus.RaiseUIModalStateChanged(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ReturnToMainMenu();
            }
            if (MainMenuUI.Instance != null)
            {
                MainMenuUI.Instance.Open();
            }
            else if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            {
                SceneManager.LoadScene("MainMenu");
            }
        }
    }
}
