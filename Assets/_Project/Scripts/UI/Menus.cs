// ============================================================================
// Menus.cs — Giao diện menu chính
// ============================================================================

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DeadlineRush.Core;

namespace DeadlineRush.UI
{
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

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewRun();
            }

            if (SceneManager.GetActiveScene().name != gameSceneName)
            {
                if (Application.CanStreamedLevelBeLoaded(gameSceneName))
                {
                    SceneManager.LoadScene(gameSceneName);
                    return;
                }

                Debug.LogWarning($"[MainMenuUI] Scene '{gameSceneName}' cannot be loaded (missing from Build Settings?).");
            }

            Close();
        }

        public void OnMemoryClicked()
        {
            MemoryUI memory = MemoryUI.Instance != null
                ? MemoryUI.Instance
                : FindAnyObjectByType<MemoryUI>(FindObjectsInactive.Include);

            if (memory != null)
            {
                memory.OpenMemory();
            }
            else
            {
                Debug.LogWarning("[MainMenuUI] MemoryUI not found in scene.");
            }
        }

        public void OnSettingsClicked()
        {
            SettingsUI settings = SettingsUI.Instance != null
                ? SettingsUI.Instance
                : FindAnyObjectByType<SettingsUI>(FindObjectsInactive.Include);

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
