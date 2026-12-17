// ============================================================================
// EndingUI.cs — Màn hình kết thúc (M10)
// ============================================================================

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using DeadlineRush.Core;

namespace DeadlineRush.UI
{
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
