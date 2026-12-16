// ============================================================================
// MemoryUI.cs — Mục Ký ức vĩnh viễn qua mọi Run (M10, M6)
// Tách biệt hoàn toàn với JournalUI. Đọc từ MemoryData.unlockedAttempts (giữ nguyên khi New Game)
// ============================================================================

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using DeadlineRush.Core;

namespace DeadlineRush.UI
{
    /// <summary>
    /// Giao diện Ký Ức (Memory Archive): lưu trữ các tệp ATTEMPT đã từng mở qua TẤT CẢ các lần chơi.
    /// Không bao giờ bị xóa khi người chơi bấm New Game.
    /// </summary>
    public class MemoryUI : MonoBehaviour
    {
        public static MemoryUI Instance { get; private set; }

        [Header("Panels")]
        [SerializeField] private GameObject memoryPanel;
        [SerializeField] private Transform attemptGridContainer;
        [SerializeField] private TextMeshProUGUI statsSummaryText;

        [Header("Reading Area")]
        [SerializeField] private TextMeshProUGUI selectedAttemptTitleText;
        [SerializeField] private TextMeshProUGUI selectedAttemptTimestampText;
        [SerializeField] private TextMeshProUGUI selectedAttemptContentText;

        [Header("Close")]
        [SerializeField] private Button closeButton;

        public bool IsOpen { get; private set; }
        private int _selectedAttemptNum = 1;
        private Button _openButton;
        private const string AttemptPreferencePrefix = "Unlocked_ATTEMPT_";

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResolveOpenButton();
            BindAttemptFolderItems();

            if (memoryPanel != null) memoryPanel.SetActive(false);
            if (_openButton != null) _openButton.onClick.AddListener(ToggleMemory);
            if (closeButton != null)
            {
                EnsureButtonCanReceiveClicks(closeButton);
                closeButton.onClick.AddListener(CloseMemory);
            }
        }

        private void OnEnable()
        {
            EventBus.OnAttemptOpened += HandleAttemptOpened;
        }

        private void OnDisable()
        {
            EventBus.OnAttemptOpened -= HandleAttemptOpened;
        }

        private void Update()
        {
            // Phím tắt mở/đóng Ký ức: phím M (chỉ cho mở khi không bị Modal khác hoặc PauseMenu chặn)
            if (UIInputHelper.IsKeyPressed(Key.M))
            {
                if (IsOpen)
                {
                    CloseMemory();
                    return;
                }

                bool pauseOpen = PauseMenuUI.Instance != null && PauseMenuUI.Instance.IsOpen;
                if (!pauseOpen && !UIInputHelper.IsAnyGameplayModalOpen())
                {
                    OpenMemory();
                }
                return;
            }

            if (IsOpen && UIInputHelper.IsCancelPressed())
            {
                UIInputHelper.ConsumeCancelThisFrame();
                CloseMemory();
            }
        }

        public void ToggleMemory()
        {
            if (IsOpen) CloseMemory();
            else if ((PauseMenuUI.Instance == null || !PauseMenuUI.Instance.IsOpen)
                     && !UIInputHelper.IsAnyGameplayModalOpen())
            {
                OpenMemory();
            }
        }

        public void OpenMemory()
        {
            MigrateLegacyUnlocks();
            IsOpen = true;
            EventBus.RaiseUIModalStateChanged(true);

            if (memoryPanel != null)
            {
                memoryPanel.transform.SetAsLastSibling();
                memoryPanel.SetActive(true);
            }
            if (closeButton != null)
            {
                closeButton.gameObject.SetActive(true);
                closeButton.enabled = true;
                closeButton.interactable = true;
                closeButton.transform.SetAsLastSibling();
            }

            SelectAttempt(_selectedAttemptNum);
            RefreshMemoryGrid();
            if (attemptGridContainer != null)
            {
                ScrollRect scrollRect = attemptGridContainer.GetComponentInParent<ScrollRect>();
                if (scrollRect != null) scrollRect.verticalNormalizedPosition = 1f;
            }
            Debug.Log("[MemoryUI] Permanent Memory Archive opened.");
        }

        public void CloseMemory()
        {
            IsOpen = false;
            if (memoryPanel != null) memoryPanel.SetActive(false);

            EventBus.RaiseUIModalStateChanged(false);
            Debug.Log("[MemoryUI] Permanent Memory Archive closed.");
        }

        private void HandleAttemptOpened(int num)
        {
            SaveUnlockedAttempt(num);
            if (IsOpen) RefreshMemoryGrid();
        }

        public void RefreshMemoryGrid()
        {
            int unlockedCount = 0;
            for (int i = 1; i <= GameConfig.TotalAttempts; i++)
            {
                if (IsAttemptUnlocked(i)) unlockedCount++;
            }

            if (statsSummaryText != null)
            {
                statsSummaryText.gameObject.SetActive(true);
                statsSummaryText.enabled = true;
                statsSummaryText.raycastTarget = false;
                statsSummaryText.text = $"KÝ ỨC ĐÃ MỞ KHÓA: {unlockedCount}/{GameConfig.TotalAttempts} TỆP";
            }

            if (attemptGridContainer == null)
            {
                Debug.LogWarning("[MemoryUI] Memory grid content reference is missing.", this);
                return;
            }

            AttemptListTextNumberer[] items =
                attemptGridContainer.GetComponentsInChildren<AttemptListTextNumberer>(true);
            foreach (AttemptListTextNumberer item in items)
            {
                int attemptNum = item.AttemptNumber;
                bool isUnlocked = IsAttemptUnlocked(attemptNum);
                var data = ContentDataProvider.GetAttempt(attemptNum);
                item.SetAttempt(attemptNum, isUnlocked, data != null && data.isKeyAttempt);

                TextMeshProUGUI label = item.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null)
                {
                    label.color = isUnlocked ? Color.white : new Color(0.42f, 0.42f, 0.42f, 1f);
                    label.raycastTarget = false;
                }
            }

        }

        public void SelectAttempt(int attemptNum)
        {
            _selectedAttemptNum = attemptNum;
            bool isUnlocked = IsAttemptUnlocked(attemptNum);

            if (!isUnlocked)
            {
                if (selectedAttemptTitleText != null)
                    selectedAttemptTitleText.text = $"TỆP DỮ LIỆU: ATTEMPT_{attemptNum:00} — [BỊ KHÓA]";
                if (selectedAttemptTimestampText != null)
                    selectedAttemptTimestampText.text = "Ghi nhận lúc: [KHÔNG XÁC ĐỊNH]";
                if (selectedAttemptContentText != null)
                    selectedAttemptContentText.text = "Tệp tin nhật ký này chưa từng được giải mã trong bất kỳ vòng lặp nào.\nHãy khám phá máy tính KTX và phòng máy khi tiến độ cao hoặc sau 22:00 để mở khóa!";
                return;
            }

            var data = ContentDataProvider.GetAttempt(attemptNum);
            if (data != null)
            {
                if (selectedAttemptTitleText != null)
                    selectedAttemptTitleText.text = $"TỆP DỮ LIỆU: ATTEMPT_{attemptNum:00}";
                if (selectedAttemptTimestampText != null)
                    selectedAttemptTimestampText.text = $"Ghi nhận lúc: {data.timestamp}";
                if (selectedAttemptContentText != null) selectedAttemptContentText.text = data.content;
            }
            else
            {
                if (selectedAttemptTitleText != null)
                    selectedAttemptTitleText.text = $"TỆP DỮ LIỆU: ATTEMPT_{attemptNum:00}";
                if (selectedAttemptTimestampText != null)
                    selectedAttemptTimestampText.text = "Ghi nhận lúc: [KHÔNG XÁC ĐỊNH]";
                if (selectedAttemptContentText != null) selectedAttemptContentText.text = "[Dữ liệu tệp tin đang được phục hồi...]";
            }
        }

        private void ResolveOpenButton()
        {
            foreach (Button button in GetComponentsInChildren<Button>(true))
            {
                if (!button.gameObject.name.Equals("BtnMemory", StringComparison.OrdinalIgnoreCase)) continue;

                _openButton = button;
                break;
            }
        }

        private void BindAttemptFolderItems()
        {
            if (attemptGridContainer == null) return;

            AttemptListTextNumberer[] items =
                attemptGridContainer.GetComponentsInChildren<AttemptListTextNumberer>(true);
            foreach (AttemptListTextNumberer item in items)
            {
                int attemptNum = item.AttemptNumber;
                Button button = item.GetComponent<Button>()
                    ?? item.GetComponentInChildren<Button>(true);
                if (button == null)
                {
                    Debug.LogWarning($"[MemoryUI] ATTEMPT_{attemptNum:00} has no Button component.", item);
                    continue;
                }

                EnsureButtonCanReceiveClicks(button);
                button.onClick.AddListener(() => SelectAttempt(attemptNum));
            }
        }

        private static void EnsureButtonCanReceiveClicks(Button button)
        {
            Graphic raycastGraphic = button.targetGraphic;
            if (raycastGraphic == null)
            {
                raycastGraphic = button.GetComponent<Graphic>()
                    ?? button.GetComponentInChildren<Graphic>(true);
                button.targetGraphic = raycastGraphic;
            }

            if (raycastGraphic == null)
            {
                Debug.LogWarning("[MemoryUI] Button has no Graphic to receive pointer input.", button);
                return;
            }

            raycastGraphic.enabled = true;
            raycastGraphic.raycastTarget = true;
            button.interactable = true;
        }

        private static bool IsAttemptUnlocked(int attemptNum)
        {
            if (attemptNum < 1 || attemptNum > GameConfig.TotalAttempts) return false;
            return PlayerPrefs.GetInt(GetAttemptPreferenceKey(attemptNum), 0) == 1;
        }

        private static void SaveUnlockedAttempt(int attemptNum)
        {
            if (attemptNum < 1 || attemptNum > GameConfig.TotalAttempts)
            {
                Debug.LogWarning($"[MemoryUI] Cannot persist invalid ATTEMPT_{attemptNum:00}.");
                return;
            }

            PlayerPrefs.SetInt(GetAttemptPreferenceKey(attemptNum), 1);
            PlayerPrefs.Save();
        }

        private static string GetAttemptPreferenceKey(int attemptNum)
        {
            return $"{AttemptPreferencePrefix}{attemptNum:00}";
        }

        private void MigrateLegacyUnlocks()
        {
            var memory = GameManager.Instance != null ? GameManager.Instance.Memory : null;
            if (memory == null || memory.unlockedAttempts == null) return;

            bool changed = false;
            foreach (int attemptNum in memory.unlockedAttempts)
            {
                if (attemptNum < 1 || attemptNum > GameConfig.TotalAttempts) continue;

                string key = GetAttemptPreferenceKey(attemptNum);
                if (PlayerPrefs.GetInt(key, 0) == 1) continue;

                PlayerPrefs.SetInt(key, 1);
                changed = true;
            }

            if (changed) PlayerPrefs.Save();
        }
    }
}
