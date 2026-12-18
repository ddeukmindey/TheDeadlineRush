// ============================================================================
// ComputerUI.cs — Màn hình Terminal máy tính (M10, M3, M6, M9)
// Code đồ án, Đọc 28 tệp ATTEMPT, Lựa chọn True Ending (23:50-23:59)
// ============================================================================

using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DeadlineRush.Core;
using DeadlineRush.Systems;

namespace DeadlineRush.UI
{
    /// <summary>
    /// Giao diện máy tính phòng KTX và máy tính phòng Lab.
    /// Cho phép Code đồ án, kiểm tra tiến độ, duyệt tệp ATTEMPT và đưa ra lựa chọn cuối.
    /// </summary>
    public class ComputerUI : MonoBehaviour
    {
        public static ComputerUI Instance { get; private set; }

        [Header("Main Panels")]
        [SerializeField] private GameObject computerPanel;
        [SerializeField] private GameObject normalTabPanel;
        [SerializeField] private GameObject attemptTabPanel;
        [SerializeField] private GameObject finalChoicePanel;

        [Header("Computer Tabs")]
        [SerializeField] private Button codeTabButton;
        [SerializeField] private Button attemptTabButton;
        [SerializeField] private TextMeshProUGUI codeDisplayText;
        [SerializeField, TextArea(6, 18)] private string initialCodeDisplayText =
            "// PROJECT_CODE.C\n// Project Progress: 0%\n// Deadline: 23:59\n\n// Start coding...";

        [Header("Project Progress Display")]
        [SerializeField] private Slider progressSlider;
        [SerializeField] private TextMeshProUGUI progressText;
        [SerializeField] private GameObject submissionSuccessfulBanner;

        [Header("Actions")]
        [SerializeField] private Button codeButton;
        [SerializeField] private ActionDefinition codeActionDef; // ScriptableObject nếu có

        [Header("ATTEMPT Viewer")]
        [SerializeField] private GameObject attemptListPanel;
        [SerializeField] private Transform attemptListContainer;
        [SerializeField] private GameObject attemptListItemPrefab;
        [SerializeField] private TextMeshProUGUI attemptTitleText;
        [SerializeField] private GameObject attemptBodyPanel;
        [SerializeField] private TextMeshProUGUI attemptContentText;

        [Header("Final Choice (23:50 - 23:59)")]
        [SerializeField] private Button submitProjectButton;
        [SerializeField] private Button deleteAndDisconnectButton;

        [Header("Close")]
        [SerializeField] private Button closeButton;

        public bool IsOpen { get; private set; }
        public bool IsInFinalChoice { get; private set; }
        private int _currentSelectedAttempt = 1;
        private bool _isAttemptTabSelected;
        private bool _hasSelectedAttempt;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResolveSceneReferences();

            if (computerPanel != null) computerPanel.SetActive(false);
            if (finalChoicePanel != null) finalChoicePanel.SetActive(false);

            if (codeButton != null) codeButton.onClick.AddListener(OnCodeButtonClicked);
            if (codeTabButton != null) codeTabButton.onClick.AddListener(ShowCodeTab);
            if (attemptTabButton != null) attemptTabButton.onClick.AddListener(ShowAttemptTab);
            if (submitProjectButton != null) submitProjectButton.onClick.AddListener(OnSubmitProjectClicked);
            if (deleteAndDisconnectButton != null) deleteAndDisconnectButton.onClick.AddListener(OnDeleteAndDisconnectClicked);
            if (closeButton != null) closeButton.onClick.AddListener(CloseComputer);

            if (codeDisplayText != null && string.IsNullOrWhiteSpace(codeDisplayText.text))
            {
                codeDisplayText.text = initialCodeDisplayText;
            }

            BindAttemptButtons();
            ShowCodeTab();
        }

        private void OnEnable()
        {
            EventBus.OnStatsChanged += HandleStatsChanged;
            EventBus.OnTimeChanged += HandleTimeChanged;
            EventBus.OnAttemptOpened += HandleAttemptOpened;
            EventBus.OnClueAdded += HandleClueAdded;
            EventBus.OnGameEventTriggered += HandleGameEventTriggered;
        }

        private void OnDisable()
        {
            EventBus.OnStatsChanged -= HandleStatsChanged;
            EventBus.OnTimeChanged -= HandleTimeChanged;
            EventBus.OnAttemptOpened -= HandleAttemptOpened;
            EventBus.OnClueAdded -= HandleClueAdded;
            EventBus.OnGameEventTriggered -= HandleGameEventTriggered;
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (UIInputHelper.IsCancelPressed())
            {
                UIInputHelper.ConsumeCancelThisFrame();
                if (finalChoicePanel != null && finalChoicePanel.activeSelf)
                {
                    Debug.Log("[ComputerUI] Cannot close Computer during final choice (23:50-23:59)!");
                }
                else
                {
                    CloseComputer();
                }
            }
        }

        // ─── Mở & Đóng Máy tính ───────────────────────────────────────────
        public void OpenComputer()
        {
            IsOpen = true;
            EventBus.RaiseUIModalStateChanged(true);

            if (computerPanel != null)
            {
                computerPanel.transform.SetAsLastSibling();
                computerPanel.SetActive(true);
            }

            RefreshUI();
            CheckFinalChoiceConditions();
            if (!IsInFinalChoice)
            {
                ShowCodeTab();
            }

            Debug.Log("[ComputerUI] Computer terminal opened.");
        }

        public void CloseComputer()
        {
            if (finalChoicePanel != null && finalChoicePanel.activeSelf) return;
            if (finalChoicePanel == null && IsInFinalChoice) return;

            IsOpen = false;
            if (computerPanel != null) computerPanel.SetActive(false);

            UIInputHelper.RaiseModalClosedIfNoneRemaining();
            Debug.Log("[ComputerUI] Computer terminal closed.");
        }

        public void CloseComputerForDialogue()
        {
            IsOpen = false;
            if (computerPanel != null) computerPanel.SetActive(false);
        }

        // ─── Làm mới giao diện ────────────────────────────────────────────
        private void RefreshUI()
        {
            var run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            int progress = run != null ? run.progress : 0;

            if (progressSlider != null) progressSlider.value = progress;
            if (progressText != null) progressText.text = $"TIẾN ĐỘ ĐỒ ÁN: {progress}%";

            bool isComplete = progress >= 100;
            if (submissionSuccessfulBanner != null)
            {
                submissionSuccessfulBanner.SetActive(isComplete);
            }

            RefreshAttemptAvailability();
        }

        private void CheckFinalChoiceConditions()
        {
            var run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            bool canShowFinalChoice = run != null &&
                                      run.CoreClueCount == 3 &&
                                      (run.progress >= 100 || (run.minute >= GameConfig.FinalChoiceMinuteMin && run.secretAreaOpened));

            IsInFinalChoice = canShowFinalChoice;
            if (finalChoicePanel != null) finalChoicePanel.SetActive(canShowFinalChoice);
            if (canShowFinalChoice)
            {
                _isAttemptTabSelected = false;
            }

            ApplyTabState();
        }

        private void HandleStatsChanged(int energy, int stress, int progress)
        {
            if (!IsOpen) return;
            RefreshUI();
            CheckFinalChoiceConditions();

            var run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            if (run != null && progress >= 60 && !run.flags.Contains("flag_60pct_phone_alert"))
            {
                run.flags.Add("flag_60pct_phone_alert");
                run.flags.Add("flag_phone_alert_red");

                if (run.currentArea == AreaId.Dorm)
                {
                    CloseComputer();
                    EventBus.RaiseDialogueRequested("dlg_60pct_dorm", false);
                }
                else if (run.currentArea == AreaId.Lab)
                {
                    run.flags.Add("flag_must_check_phone");
                    CloseComputer();
                    EventBus.RaiseDialogueRequested("dlg_60pct_lab", false);
                }
            }
        }

        private void HandleTimeChanged(int minute, WorldPhase phase)
        {
            if (!IsOpen) return;
            RefreshUI();
            CheckFinalChoiceConditions();
        }

        private void HandleAttemptOpened(int attemptNum)
        {
            if (IsOpen)
            {
                RefreshAttemptAvailability();
                SelectAttempt(attemptNum);
            }
        }

        private void HandleClueAdded(string clueId, bool isCore)
        {
            if (IsOpen) CheckFinalChoiceConditions();
        }

        private void HandleGameEventTriggered(string eventId)
        {
            if (eventId != "E06" || !CanViewAttempts()) return;
            if (DialogueRunner.Instance != null && DialogueRunner.Instance.IsOpen && DialogueRunner.Instance.IsMandatory)
            {
                return;
            }

            OpenComputer();
            if (IsInFinalChoice) return;

            ShowAttemptTab();
            OnAttemptItemClicked(GameConfig.Attempt27);
        }

        private void ResolveSceneReferences()
        {
            if (computerPanel == null) return;

            Transform root = computerPanel.transform;
            if (normalTabPanel == null)
            {
                Transform tab = FindDescendant(root, "NormalTab");
                normalTabPanel = tab != null ? tab.gameObject : null;
            }

            if (attemptTabPanel == null)
            {
                Transform tab = FindDescendant(root, "AttemptTab");
                attemptTabPanel = tab != null ? tab.gameObject : null;
            }

            if (closeButton == null) closeButton = FindButton(root, "BtnCloseComp");
            if (codeTabButton == null) codeTabButton = FindButton(root, "BtnTabCode");
            if (attemptTabButton == null) attemptTabButton = FindButton(root, "BtnTabAttempt");

            Transform codeTextTransform = FindDescendant(root, "CodeDisplayText");
            if (codeTextTransform == null) codeTextTransform = FindDescendant(root, "ContentCode");
            if (codeDisplayText == null && codeTextTransform != null)
            {
                codeDisplayText = codeTextTransform.GetComponent<TextMeshProUGUI>();
                if (codeDisplayText == null)
                {
                    codeDisplayText = codeTextTransform.GetComponentInChildren<TextMeshProUGUI>(true);
                }
            }

            if (attemptTitleText == null) attemptTitleText = FindText(root, "AttemptTitle");
            if (attemptContentText == null) attemptContentText = FindText(root, "AttemptBody");

            Transform listTransform = FindDescendant(root, "AttemptList");
            Transform bodyTransform = FindDescendant(root, "AttemptBody");
            if (attemptListPanel == null && listTransform != null)
            {
                attemptListPanel = listTransform.gameObject;
            }
            if (attemptBodyPanel == null && bodyTransform != null)
            {
                attemptBodyPanel = bodyTransform.gameObject;
            }

            if (attemptListContainer == null)
            {
                ScrollRect scrollRect = listTransform != null
                    ? listTransform.GetComponent<ScrollRect>()
                    : null;
                attemptListContainer = scrollRect != null && scrollRect.content != null
                    ? scrollRect.content
                    : listTransform;
            }
        }

        private void BindAttemptButtons()
        {
            if (attemptListContainer == null)
            {
                Debug.LogWarning("[ComputerUI] ATTEMPT list container was not found.", this);
                return;
            }

            for (int attemptNumber = 1; attemptNumber <= GameConfig.TotalAttempts; attemptNumber++)
            {
                int number = attemptNumber;
                AttemptListTextNumberer item = FindAttemptItem(number);

                if (item == null && attemptListItemPrefab != null)
                {
                    GameObject itemObject = Instantiate(attemptListItemPrefab, attemptListContainer, false);
                    itemObject.name = $"ATTEMPT_{number:00}";
                    item = itemObject.GetComponent<AttemptListTextNumberer>();
                    if (item == null) item = itemObject.AddComponent<AttemptListTextNumberer>();
                }

                if (item == null)
                {
                    Debug.LogWarning($"[ComputerUI] ATTEMPT_{number:00} has no list item.", this);
                    continue;
                }

                item.SetAttempt(number, false, false);
                Button itemButton = item.GetComponent<Button>();
                if (itemButton == null)
                {
                    itemButton = item.GetComponentInChildren<Button>(true);
                }
                if (itemButton != null)
                {
                    EnsureAttemptButtonCanReceiveClicks(itemButton);
                    itemButton.onClick.AddListener(() => OnAttemptItemClicked(number));
                }
                else
                {
                    Debug.LogWarning($"[ComputerUI] ATTEMPT_{number:00} has no Button component.", item);
                }
            }
        }

        private static void EnsureAttemptButtonCanReceiveClicks(Button button)
        {
            Graphic raycastGraphic = button.targetGraphic;
            if (raycastGraphic == null)
            {
                raycastGraphic = button.GetComponent<Graphic>();
                if (raycastGraphic == null)
                {
                    raycastGraphic = button.GetComponentInChildren<Graphic>(true);
                }
                button.targetGraphic = raycastGraphic;
            }

            if (raycastGraphic == null)
            {
                Debug.LogWarning("[ComputerUI] ATTEMPT button has no Graphic to receive pointer input.", button);
                return;
            }

            raycastGraphic.enabled = true;
            raycastGraphic.raycastTarget = true;
        }

        private AttemptListTextNumberer FindAttemptItem(int attemptNumber)
        {
            AttemptListTextNumberer[] items =
                attemptListContainer.GetComponentsInChildren<AttemptListTextNumberer>(true);
            foreach (AttemptListTextNumberer item in items)
            {
                if (item.AttemptNumber == attemptNumber) return item;
            }

            return null;
        }

        private void RefreshAttemptAvailability()
        {
            var memory = GameManager.Instance != null ? GameManager.Instance.Memory : null;

            if (attemptListContainer != null)
            {
                AttemptListTextNumberer[] items =
                    attemptListContainer.GetComponentsInChildren<AttemptListTextNumberer>(true);
                foreach (AttemptListTextNumberer item in items)
                {
                    int number = item.AttemptNumber;
                    AttemptData data = ContentDataProvider.GetAttempt(number);
                    bool hasBeenOpened = memory != null && memory.HasUnlockedAttempt(number);
                    item.SetAttempt(number, hasBeenOpened, data != null && data.isKeyAttempt);
                }
            }

            bool canViewAttempts = CanViewAttempts();
            if (!canViewAttempts && _isAttemptTabSelected)
            {
                _isAttemptTabSelected = false;
            }

            ApplyTabState();
        }

        private bool CanViewAttempts()
        {
            var run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            return run != null &&
                   (run.progress >= GameConfig.Attempt27ProgressMin ||
                    run.minute >= GameConfig.Attempt27MinuteMin);
        }

        private void ApplyTabState()
        {
            bool finalChoiceActive = finalChoicePanel != null && finalChoicePanel.activeSelf;
            bool canViewAttempts = CanViewAttempts();
            bool showAttemptTab = !finalChoiceActive && _isAttemptTabSelected && canViewAttempts;

            if (normalTabPanel != null)
            {
                normalTabPanel.SetActive(!finalChoiceActive && !showAttemptTab);
            }

            if (attemptTabPanel != null)
            {
                attemptTabPanel.SetActive(showAttemptTab);
            }

            if (attemptListPanel != null)
            {
                attemptListPanel.SetActive(showAttemptTab && !_hasSelectedAttempt);
            }

            if (attemptTitleText != null)
            {
                attemptTitleText.gameObject.SetActive(showAttemptTab && _hasSelectedAttempt);
            }

            if (attemptBodyPanel != null)
            {
                attemptBodyPanel.SetActive(showAttemptTab && _hasSelectedAttempt);
            }
            else if (attemptContentText != null)
            {
                attemptContentText.gameObject.SetActive(showAttemptTab && _hasSelectedAttempt);
            }

            if (codeTabButton != null)
            {
                codeTabButton.gameObject.SetActive(!finalChoiceActive);
            }

            if (attemptTabButton != null)
            {
                attemptTabButton.gameObject.SetActive(!finalChoiceActive && canViewAttempts);
            }

            if (closeButton != null)
            {
                closeButton.gameObject.SetActive(!finalChoiceActive);
            }
        }

        public void ShowCodeTab()
        {
            _isAttemptTabSelected = false;
            ApplyTabState();
        }

        public void ShowAttemptTab()
        {
            if (!IsOpen || IsInFinalChoice || !CanViewAttempts()) return;

            _isAttemptTabSelected = true;
            _hasSelectedAttempt = false;
            ApplyTabState();
        }

        private static Transform FindDescendant(Transform root, string objectName)
        {
            if (root == null) return null;

            foreach (Transform child in root)
            {
                if (child.name == objectName) return child;
                Transform found = FindDescendant(child, objectName);
                if (found != null) return found;
            }

            return null;
        }

        private static Button FindButton(Transform root, string objectName)
        {
            Transform target = FindDescendant(root, objectName);
            return target != null ? target.GetComponent<Button>() : null;
        }

        private static TextMeshProUGUI FindText(Transform root, string objectName)
        {
            Transform target = FindDescendant(root, objectName);
            if (target == null) return null;

            TextMeshProUGUI directText = target.GetComponent<TextMeshProUGUI>();
            if (directText != null && !string.IsNullOrWhiteSpace(directText.text))
            {
                return directText;
            }

            TextMeshProUGUI[] childTexts = target.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (TextMeshProUGUI childText in childTexts)
            {
                if (childText.transform != target && !string.IsNullOrWhiteSpace(childText.text))
                {
                    return childText;
                }
            }

            if (directText != null)
            {
                return directText;
            }

            return childTexts.Length > 0 ? childTexts[0] : null;
        }

        // ─── Hành động Code Đồ án ─────────────────────────────────────────
        public void OnCodeButtonClicked()
        {
            var run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            if (run != null && run.flags.Contains("flag_must_check_phone"))
            {
                CloseComputer();
                EventBus.RaiseDialogueRequested("dlg_60pct_lab", false);
                return;
            }

            if (codeActionDef != null && ActionSystem.Instance != null)
            {
                ActionSystem.Instance.RequestPerform(codeActionDef);
            }
            else
            {
                var preview = new ActionCostPreview
                {
                    actionId = "act_code",
                    displayName = "Code đồ án",
                    minutes = 20,
                    dEnergy = -15,
                    dStress = 3,
                    dProgress = 15
                };

                EventBus.RaiseActionConfirmRequested(preview, () =>
                {
                    if (codeActionDef != null && ActionSystem.Instance != null)
                    {
                        ActionSystem.Instance.RequestPerform(codeActionDef);
                    }
                });
            }
        }

        public void OnAttemptItemClicked(int attemptNum)
        {
            if (!CanViewAttempts())
            {
                if (attemptTitleText != null) attemptTitleText.text = $"ATTEMPT_{attemptNum:00} [BỊ KHÓA]";
                if (attemptContentText != null)
                    attemptContentText.text = "Tệp ATTEMPT chỉ xuất hiện khi tiến độ đạt 70% hoặc sau 22:00.";
                return;
            }

            var run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            var mem = GameManager.Instance != null ? GameManager.Instance.Memory : null;

            if (run != null && mem != null)
            {
                bool success = ClueSystem.OpenAttempt(run, mem, attemptNum);
                if (success)
                {
                    SelectAttempt(attemptNum);
                }
                else
                {
                    if (attemptTitleText != null) attemptTitleText.text = $"ATTEMPT_{attemptNum:00} [TRUY CẬP BỊ TỪ CHỐI]";
                    if (attemptContentText != null)
                        attemptContentText.text = "Bạn chưa đủ điều kiện để giải mã tệp tin này (Yêu cầu Tiến độ >= 70% hoặc sau 22:00).";
                }
            }
            else
            {
                SelectAttempt(attemptNum);
            }
        }

        public void SelectAttempt(int attemptNum)
        {
            if (!CanViewAttempts())
            {
                if (attemptTitleText != null) attemptTitleText.text = $"ATTEMPT_{attemptNum:00} [BỊ KHÓA]";
                if (attemptContentText != null)
                    attemptContentText.text = "Tệp ATTEMPT chỉ xuất hiện khi tiến độ đạt 70% hoặc sau 22:00.";
                return;
            }

            _currentSelectedAttempt = attemptNum;
            _hasSelectedAttempt = true;
            var data = ContentDataProvider.GetAttempt(attemptNum);

            if (data != null)
            {
                if (attemptTitleText != null) attemptTitleText.text = $"ATTEMPT_{attemptNum:00} - {data.timestamp}";
                if (attemptContentText != null) attemptContentText.text = data.content;
            }
            else
            {
                if (attemptTitleText != null) attemptTitleText.text = $"ATTEMPT_{attemptNum:00}";
                if (attemptContentText != null) attemptContentText.text = "[Nội dung đang được giải mã...]";
            }

            ApplyTabState();
        }

        // ─── Lựa chọn cuối cùng (Final Choice) ─────────────────────────────
        public void OnSubmitProjectClicked()
        {
            Debug.Log("[ComputerUI] Player chose: Submit Project!");
            ResolveFinalChoice(FinalChoice.SubmitProject);
        }

        public void OnDeleteAndDisconnectClicked()
        {
            Debug.Log("[ComputerUI] Player chose: Delete Project Copy and Disconnect!");
            ResolveFinalChoice(FinalChoice.DeleteAndDisconnect);
        }

        private void ResolveFinalChoice(FinalChoice choice)
        {
            var run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            if (run == null) return;

            EndingType ending = EndingResolver.Resolve(run, choice);
            IsOpen = false;
            if (computerPanel != null) computerPanel.SetActive(false);
            UIInputHelper.RaiseModalClosedIfNoneRemaining();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerEnding(ending);
            }
            else
            {
                EventBus.RaiseGameEnded(ending);
            }
        }
    }
}
