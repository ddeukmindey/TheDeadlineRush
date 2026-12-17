// ============================================================================
// CluePopupUI.cs — Hiển thị hình ảnh & nội dung chi tiết ngay khi thu thập manh mối
// Giúp người chơi nắm bắt thông tin trực tiếp để giải quyết bí ẩn
// ============================================================================

using System;
using System.Collections.Generic;
using DeadlineRush.Core;
using DeadlineRush.Systems;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DeadlineRush.UI
{
    public class CluePopupUI : MonoBehaviour
    {
        public static CluePopupUI Instance { get; private set; }

        [Serializable]
        public struct ClueSpriteEntry
        {
            public string clueId;
            public Sprite sprite;
            public Color tint;
        }

        [Header("Panel & Elements")]
        [SerializeField] private GameObject popupPanel;
        [SerializeField] private Image clueImage;
        [SerializeField] private TextMeshProUGUI clueTypeText;
        [SerializeField] private TextMeshProUGUI clueTitleText;
        [SerializeField] private TextMeshProUGUI clueDescriptionText;
        [SerializeField] private TextMeshProUGUI clueHintText;
        [SerializeField] private Button closeButton;

        [Header("Visual Mapping")]
        [SerializeField] private Sprite defaultClueSprite;
        [SerializeField] private List<ClueSpriteEntry> clueSprites = new List<ClueSpriteEntry>();

        public bool IsOpen { get; private set; }

        private readonly Queue<(string clueId, bool isCore)> _pendingQueue = new Queue<(string, bool)>();
        private float _openedUnscaledTime;
        private const float InputGraceSeconds = 0.2f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

            if (popupPanel != null) popupPanel.SetActive(false);
            if (closeButton != null) closeButton.onClick.AddListener(CloseCurrentAndShowNext);
        }

        private void OnEnable()
        {
            EventBus.OnClueAdded += HandleClueAdded;
        }

        private void OnDisable()
        {
            EventBus.OnClueAdded -= HandleClueAdded;
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (Time.unscaledTime - _openedUnscaledTime < InputGraceSeconds) return;

            if (UIInputHelper.IsCancelPressed())
            {
                UIInputHelper.ConsumeCancelThisFrame();
                CloseCurrentAndShowNext();
                return;
            }

            if (UIInputHelper.IsConfirmPressed(includeSpace: true))
            {
                CloseCurrentAndShowNext();
            }
        }

        public void ConfigureVisuals(Sprite fallbackSprite, List<ClueSpriteEntry> entries)
        {
            defaultClueSprite = fallbackSprite;
            clueSprites = entries ?? new List<ClueSpriteEntry>();
        }

        private void HandleClueAdded(string clueId, bool isCore)
        {
            if (string.IsNullOrEmpty(clueId)) return;

            // Tránh xếp chồng nếu đang mở màn hình Ending
            if (EndingUI.Instance != null && EndingUI.Instance.IsOpen) return;

            if (IsOpen)
            {
                _pendingQueue.Enqueue((clueId, isCore));
                return;
            }

            ShowClue(clueId, isCore);
        }

        public void ShowClue(string clueId, bool isCore)
        {
            ClueData data = ContentDataProvider.GetClue(clueId);

            IsOpen = true;
            _openedUnscaledTime = Time.unscaledTime;
            EventBus.RaiseUIModalStateChanged(true);

            if (popupPanel != null)
            {
                popupPanel.transform.SetAsLastSibling();
                popupPanel.SetActive(true);
            }

            if (clueTypeText != null)
            {
                clueTypeText.text = isCore ? "★ MANH MỐI CỐT LÕI" : "MANH MỐI PHỤ";
                clueTypeText.color = isCore
                    ? new Color(0.35f, 0.90f, 1.0f, 1f)
                    : new Color(1.0f, 0.82f, 0.35f, 1f);
            }

            if (clueTitleText != null)
            {
                clueTitleText.text = data != null ? data.title : clueId;
            }

            if (clueDescriptionText != null)
            {
                clueDescriptionText.textWrappingMode = TextWrappingModes.Normal;
                clueDescriptionText.text = data != null ? data.description : "Bạn vừa phát hiện một manh mối mới.";
            }

            if (clueHintText != null)
            {
                clueHintText.textWrappingMode = TextWrappingModes.Normal;
                clueHintText.text = data != null && !string.IsNullOrEmpty(data.foundHint)
                    ? $"Ghi chú: {data.foundHint}"
                    : string.Empty;
            }

            if (clueImage != null)
            {
                ApplyVisual(clueId);
            }
        }

        private void ApplyVisual(string clueId)
        {
            Sprite targetSprite = defaultClueSprite;
            Color targetColor = Color.white;

            for (int i = 0; i < clueSprites.Count; i++)
            {
                if (clueSprites[i].clueId == clueId && clueSprites[i].sprite != null)
                {
                    targetSprite = clueSprites[i].sprite;
                    targetColor = clueSprites[i].tint.a > 0f ? clueSprites[i].tint : Color.white;
                    break;
                }
            }

            clueImage.sprite = targetSprite;
            clueImage.color = targetColor;
            clueImage.preserveAspect = true;
        }

        public void CloseCurrentAndShowNext()
        {
            if (!IsOpen) return;

            if (_pendingQueue.Count > 0)
            {
                var next = _pendingQueue.Dequeue();
                ShowClue(next.clueId, next.isCore);
                return;
            }

            if (popupPanel != null) popupPanel.SetActive(false);
            IsOpen = false;

            if (DialogueRunner.Instance != null && DialogueRunner.Instance.IsOpen)
            {
                DialogueRunner.Instance.CloseDialogue();
            }

            UIInputHelper.RaiseModalClosedIfNoneRemaining();
        }
    }
}
