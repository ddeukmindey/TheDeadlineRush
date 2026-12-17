// ============================================================================
// PhoneUI.cs — Giao diện điện thoại & Tin nhắn bí ẩn (E02)
// Lắng nghe OnGameEventTriggered("E02"), hiển thị 3 lựa chọn, khóa phím Esc
// ============================================================================

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DeadlineRush.Core;

namespace DeadlineRush.UI
{
    /// <summary>
    /// Giao diện điện thoại thông minh của nhân vật.
    /// Kích hoạt khi nhận tin nhắn bí ẩn E02: "Đừng hoàn thành nó."
    /// </summary>
    public class PhoneUI : MonoBehaviour
    {
        public static PhoneUI Instance { get; private set; }

        [Header("UI Panels")]
        [SerializeField] private GameObject phonePanel;
        [SerializeField] private TextMeshProUGUI senderText;
        [SerializeField] private TextMeshProUGUI messageBodyText;
        [SerializeField] private Transform optionsContainer;
        [SerializeField] private GameObject optionPrefab;
        [SerializeField] private GameObject chatBubblePrefab;

        public bool IsOpen { get; private set; }
        public int SelectedOptionIndex { get; private set; }
        private int _openedFrame = -1;

        private Button _exitButton;
        private Button _deleteButton;
        private Button _replyButton;
        private Button _investigateButton;
        private ScrollRect _chatScrollRect;
        private RectTransform _chatContent;
        private GameObject _messageTemplate;
        private GameObject _latestReceivedMessage;

        public static readonly string FlagDelete = "flag_msg_delete";
        public static readonly string FlagReply = "flag_msg_reply";
        public static readonly string FlagInvestigate = "flag_msg_investigate";

        private readonly List<(string text, string flag)> _options = new List<(string text, string flag)>();

        public event Action<string> OnOptionSelected;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResolvePhonePanel();
            ResolvePhoneControls();
            ConfigureChat();
            BindButtons();

            if (phonePanel != null) phonePanel.SetActive(false);
        }

        private void OnEnable()
        {
            EventBus.OnGameEventTriggered += HandleGameEvent;
        }

        private void OnDisable()
        {
            EventBus.OnGameEventTriggered -= HandleGameEvent;
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Time.frameCount == _openedFrame) return;

            // Xử lý điều hướng W/S, Up/Down
            if (UIInputHelper.IsUpPressed())
            {
                SelectedOptionIndex = (SelectedOptionIndex - 1 + _options.Count) % _options.Count;
                UpdateOptionVisuals();
            }
            else if (UIInputHelper.IsDownPressed())
            {
                SelectedOptionIndex = (SelectedOptionIndex + 1) % _options.Count;
                UpdateOptionVisuals();
            }

            // Xác nhận lựa chọn
            if (UIInputHelper.IsConfirmPressed())
            {
                SelectOption(SelectedOptionIndex);
                return;
            }

            // Quy tắc chống né lựa chọn: Esc bị khóa hoàn toàn trong E02
            if (UIInputHelper.IsCancelPressed())
            {
                UIInputHelper.ConsumeCancelThisFrame();
                Debug.Log("[PhoneUI] Cannot close Phone during mandatory mystery message (E02). You must choose!");
            }
        }

        private void HandleGameEvent(string eventId)
        {
            if (eventId == "E02")
            {
                OpenMysteryMessage();
            }
        }

        /// <summary>
        /// Mở tin nhắn bí ẩn E02.
        /// </summary>
        public void OpenMysteryMessage()
        {
            var run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            DialogueRow message = ContentDataProvider.FindBestDialogue(
                "phone_e02",
                run != null ? run.minute : 0,
                run != null ? run.stress : 0,
                run != null ? run.flags : null);

            if (message == null)
            {
                Debug.LogError("[PhoneUI] Dialogue data for 'phone_e02' was not found.");
                return;
            }

            if (message.choices == null || message.choices.Count == 0)
            {
                Debug.LogError("[PhoneUI] Dialogue data for 'phone_e02' has no action choices.");
                return;
            }

            IsOpen = true;
            _openedFrame = Time.frameCount;
            SelectedOptionIndex = 0;
            _options.Clear();
            foreach (DialogueChoice choice in message.choices)
            {
                _options.Add((choice.text, choice.flag));
            }

            EventBus.RaiseUIModalStateChanged(true);

            if (phonePanel != null)
            {
                phonePanel.transform.SetAsLastSibling();
                phonePanel.SetActive(true);
            }
            if (senderText != null && !string.IsNullOrWhiteSpace(message.speaker))
            {
                senderText.text = message.speaker;
            }
            ClearChatMessages();
            ReceiveMessage(message.text);

            UpdateOptionVisuals();
            Debug.Log("[PhoneUI] E02 Mystery Message opened.");
        }

        /// <summary>
        /// Thêm tin nhắn mới nhận được vào cuộc trò chuyện trên điện thoại.
        /// </summary>
        public void ReceiveMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                Debug.LogWarning("[PhoneUI] Cannot display an empty message.");
                return;
            }

            _latestReceivedMessage = AddChatMessage(message);
        }

        private void UpdateOptionVisuals()
        {
            bool hasSceneButtons = _deleteButton != null || _replyButton != null || _investigateButton != null;

            if (hasSceneButtons)
            {
                if (SelectedOptionIndex >= 0 && SelectedOptionIndex < _options.Count)
                {
                    string selectedFlag = _options[SelectedOptionIndex].flag;
                    Button targetBtn = selectedFlag == FlagDelete ? _deleteButton
                        : selectedFlag == FlagReply ? _replyButton
                        : selectedFlag == FlagInvestigate ? _investigateButton
                        : null;
                    if (targetBtn != null)
                    {
                        targetBtn.Select();
                    }
                }
                return;
            }

            if (optionsContainer == null) return;

            foreach (Transform child in optionsContainer) Destroy(child.gameObject);

            for (int i = 0; i < _options.Count; i++)
            {
                var opt = _options[i];
                if (optionPrefab != null)
                {
                    var go = Instantiate(optionPrefab, optionsContainer);
                    var text = go.GetComponentInChildren<TextMeshProUGUI>();
                    if (text != null)
                    {
                        string prefix = (i == SelectedOptionIndex) ? "> " : "  ";
                        text.text = prefix + opt.text;
                        text.color = (i == SelectedOptionIndex) ? Color.yellow : Color.white;
                    }

                    Button button = go.GetComponent<Button>();
                    if (button != null)
                    {
                        int optionIndex = i;
                        button.onClick.AddListener(() => SelectOption(optionIndex));
                    }
                }
            }
        }

        private void SelectOptionByFlag(string flag)
        {
            int index = _options.FindIndex(option => option.flag == flag);
            if (index >= 0)
            {
                SelectOption(index);
            }
        }

        public void SelectOption(int index)
        {
            if (index < 0 || index >= _options.Count) return;

            string selectedFlag = _options[index].flag;

            // Thêm flag vào RunState
            var run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            if (run != null)
            {
                run.flags.Add(selectedFlag);
                Debug.Log($"[PhoneUI] Player chose option: {_options[index].text}. Flag: {selectedFlag}");
            }

            if (selectedFlag == FlagDelete)
            {
                if (_latestReceivedMessage != null)
                {
                    Destroy(_latestReceivedMessage);
                    _latestReceivedMessage = null;
                }
            }
            OnOptionSelected?.Invoke(selectedFlag);
            ClosePhone();

            // Nếu người chơi chọn Trả lời hoặc Điều tra, phát đoạn hội thoại phản hồi tiếp theo
            if (selectedFlag == FlagReply)
            {
                EventBus.RaiseDialogueRequested("phone_reply", false);
            }
            else if (selectedFlag == FlagInvestigate)
            {
                EventBus.RaiseDialogueRequested("phone_investigate", false);
            }
        }

        public void ClosePhone()
        {
            IsOpen = false;
            if (phonePanel != null) phonePanel.SetActive(false);

            UIInputHelper.RaiseModalClosedIfNoneRemaining();
            Debug.Log("[PhoneUI] Phone closed.");
        }

        private void ResolvePhonePanel()
        {
            if (phonePanel == null) return;

            Transform ancestor = phonePanel.transform;
            while (ancestor != null && ancestor.name != "PhonePanel")
            {
                ancestor = ancestor.parent;
            }

            if (ancestor != null)
            {
                phonePanel = ancestor.gameObject;
            }
        }

        private void ResolvePhoneControls()
        {
            if (phonePanel == null) return;

            foreach (Button button in phonePanel.GetComponentsInChildren<Button>(true))
            {
                switch (button.gameObject.name.ToLowerInvariant())
                {
                    case "btnexit":
                    case "btn_exit":
                        _exitButton = button;
                        break;
                    case "btndelete":
                        _deleteButton = button;
                        break;
                    case "btnreply":
                        _replyButton = button;
                        break;
                    case "btninvestigate":
                        _investigateButton = button;
                        break;
                }
            }

            foreach (ScrollRect scrollRect in phonePanel.GetComponentsInChildren<ScrollRect>(true))
            {
                if (scrollRect.gameObject.name == "MessageContainer")
                {
                    _chatScrollRect = scrollRect;
                    break;
                }
            }
        }

        private void BindButtons()
        {
            if (_exitButton != null) _exitButton.onClick.AddListener(ClosePhone);
            if (_deleteButton != null) _deleteButton.onClick.AddListener(() => SelectOptionByFlag(FlagDelete));
            if (_replyButton != null) _replyButton.onClick.AddListener(() => SelectOptionByFlag(FlagReply));
            if (_investigateButton != null) _investigateButton.onClick.AddListener(() => SelectOptionByFlag(FlagInvestigate));
        }

        private void ConfigureChat()
        {
            if (_chatScrollRect == null) return;

            RectTransform viewport = _chatScrollRect.transform as RectTransform;
            if (viewport == null) return;

            RectTransform currentContent = _chatScrollRect.content;
            if (currentContent != null && currentContent != viewport)
            {
                _chatContent = currentContent;
                _chatScrollRect.viewport = viewport;
                return;
            }

            if (chatBubblePrefab == null && viewport.childCount > 0)
            {
                _messageTemplate = viewport.GetChild(0).gameObject;
            }

            ContentSizeFitter viewportFitter = viewport.GetComponent<ContentSizeFitter>();
            if (viewportFitter != null) viewportFitter.enabled = false;
            VerticalLayoutGroup viewportLayout = viewport.GetComponent<VerticalLayoutGroup>();
            if (viewportLayout != null) viewportLayout.enabled = false;

            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(0f, 165f);
            viewport.offsetMax = new Vector2(0f, -70f);

            if (viewport.GetComponent<RectMask2D>() == null)
            {
                viewport.gameObject.AddComponent<RectMask2D>();
            }

            List<Transform> existingChildren = new List<Transform>();
            foreach (Transform child in viewport) existingChildren.Add(child);

            GameObject contentObject = new GameObject("ChatContent", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            _chatContent = contentObject.GetComponent<RectTransform>();
            _chatContent.SetParent(viewport, false);
            _chatContent.anchorMin = new Vector2(0f, 1f);
            _chatContent.anchorMax = new Vector2(1f, 1f);
            _chatContent.pivot = new Vector2(0.5f, 1f);
            _chatContent.anchoredPosition = Vector2.zero;
            _chatContent.sizeDelta = Vector2.zero;

            VerticalLayoutGroup contentLayout = contentObject.GetComponent<VerticalLayoutGroup>();
            contentLayout.childAlignment = TextAnchor.UpperLeft;
            contentLayout.spacing = 8f;
            contentLayout.childControlWidth = false;
            contentLayout.childControlHeight = false;
            contentLayout.childForceExpandWidth = false;
            contentLayout.childForceExpandHeight = false;

            ContentSizeFitter contentFitter = contentObject.GetComponent<ContentSizeFitter>();
            contentFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            contentFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            if (_messageTemplate != null)
            {
                _messageTemplate.transform.SetParent(_chatContent, false);
                _messageTemplate.SetActive(false);
            }

            foreach (Transform child in existingChildren)
            {
                if (child.gameObject != _messageTemplate)
                {
                    Destroy(child.gameObject);
                }
            }

            _chatScrollRect.viewport = viewport;
            _chatScrollRect.content = _chatContent;
            _chatScrollRect.horizontal = false;
            _chatScrollRect.vertical = true;
            _chatScrollRect.movementType = ScrollRect.MovementType.Clamped;
        }

        private GameObject AddChatMessage(string message)
        {
            GameObject prefab = chatBubblePrefab != null ? chatBubblePrefab : _messageTemplate;
            if (_chatContent == null || prefab == null)
            {
                if (messageBodyText != null)
                {
                    messageBodyText.text = message;
                    return null;
                }

                if (messageBodyText == null)
                {
                    Debug.LogError("[PhoneUI] No chat content or message text is configured.");
                }
                return null;
            }

            GameObject bubble = Instantiate(prefab, _chatContent, false);
            bubble.SetActive(true);

            TextMeshProUGUI text = bubble.GetComponentInChildren<TextMeshProUGUI>(true);
            if (text == null)
            {
                Debug.LogError($"[PhoneUI] Message prefab '{prefab.name}' has no TextMeshProUGUI component.");
                Destroy(bubble);
                return null;
            }

            text.text = message;
            text.ForceMeshUpdate();
            StartCoroutine(ScrollToLatestMessage());
            return bubble;
        }

        private void ClearChatMessages()
        {
            _latestReceivedMessage = null;
            if (_chatContent == null) return;

            foreach (Transform child in _chatContent)
            {
                if (_messageTemplate != null && child.gameObject == _messageTemplate) continue;

                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private IEnumerator ScrollToLatestMessage()
        {
            yield return null;
            if (_chatScrollRect == null || _chatContent == null) yield break;

            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_chatContent);
            Canvas.ForceUpdateCanvases();

            RectTransform viewport = _chatScrollRect.viewport;
            if (viewport != null && _chatContent.rect.height > viewport.rect.height + 0.5f)
            {
                _chatScrollRect.verticalNormalizedPosition = 0f;
            }
            else
            {
                _chatScrollRect.verticalNormalizedPosition = 1f;
            }
        }
    }
}
