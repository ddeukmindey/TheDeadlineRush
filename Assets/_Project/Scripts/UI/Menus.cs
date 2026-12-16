// ============================================================================
// Menus.cs — Hệ thống Menu chính (M10)
// MainMenuUI (TUYỆT ĐỐI KHÔNG CÓ NÚT CONTINUE)
// ============================================================================

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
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
}
