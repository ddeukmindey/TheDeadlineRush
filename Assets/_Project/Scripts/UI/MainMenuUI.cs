using DeadlineRush.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button exitButton;

        [SerializeField] private MainMenuScene sceneSettings;

        private bool _loading;

        [Header("Scene Navigation")]
        [SerializeField] private string gameSceneName = "Game";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            if (newGameButton != null) newGameButton.onClick.AddListener(OnNewGameClicked);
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
            if (_loading) return;

            if (SceneManager.GetActiveScene().name != gameSceneName)
            {
                // Game initializes its scene systems before starting the new run.
                _loading = SceneManager.LoadSceneAsync(gameSceneName, LoadSceneMode.Single) != null;
                return;
            }

            Close();
            if (GameManager.Instance != null)
                GameManager.Instance.StartNewRun();
        }

        public void OnSettingsClicked()
        {
            if (sceneSettings != null)
                sceneSettings.OpenSettings();
            else if (SettingsUI.Instance != null)
                SettingsUI.Instance.Open();
        }

        public void OnExitClicked()
        {
            Debug.Log("[MainMenuUI] Exit clicked. Quitting application...");
            Application.Quit();
        }
    }

}
