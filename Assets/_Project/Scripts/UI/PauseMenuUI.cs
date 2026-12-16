// ============================================================================
// PauseMenuUI.cs — Menu tạm dừng khi bấm Esc trong lúc chơi (M10)
// ============================================================================

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DeadlineRush.Core;

namespace DeadlineRush.UI
{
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
}
