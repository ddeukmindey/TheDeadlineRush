using DeadlineRush.Core;
using DeadlineRush.UI;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Cửa ổ khóa điện tử cuối hành lang dẫn vào SecretArea (M4).
    /// Gọi PasscodeKeypadUI kiểm tra mật mã "2728". Khi đã mở khóa, cho phép đi vào SecretArea.
    /// </summary>
    public class DoorLock : Interactable
    {
        [Header("Secret Area Link")]
        [SerializeField] private Transform secretAreaSpawn;
        [SerializeField] private Collider2D solidBlockerCollider;
        [SerializeField] private SpriteRenderer doorRenderer;
        [SerializeField] private Color lockedTint = new Color(0.85f, 0.35f, 0.35f, 1f);
        [SerializeField] private Color unlockedTint = new Color(0.4f, 0.9f, 0.5f, 1f);

        private bool _isUnlockedVisual;

        public override string PromptText
        {
            get
            {
                bool unlocked = CurrentRun != null && CurrentRun.secretAreaOpened;
                return unlocked ? "E — Vào Khu vực bí mật" : "E — Nhập mật mã mở cửa";
            }
        }

        protected override void Awake()
        {
            base.Awake();
            if (doorRenderer == null)
            {
                doorRenderer = GetComponent<SpriteRenderer>();
            }
            ApplyLockVisual(false);
        }

        private void OnEnable()
        {
            EventBus.OnGameEventTriggered += HandleGameEventTriggered;
            EventBus.OnAreaChanged += HandleAreaChanged;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EventBus.OnGameEventTriggered -= HandleGameEventTriggered;
            EventBus.OnAreaChanged -= HandleAreaChanged;
        }

        public override bool CanInteract(RunState state)
        {
            return true;
        }

        public override void Interact()
        {
            RunState run = CurrentRun;
            if (run != null && run.secretAreaOpened)
            {
                AreaManager.Instance?.TransitionTo(AreaId.SecretArea, secretAreaSpawn);
                return;
            }

            if (PasscodeKeypadUI.Instance != null)
            {
                PasscodeKeypadUI.Instance.OpenKeypad();
            }
            else
            {
                Debug.LogWarning("[DoorLock] PasscodeKeypadUI.Instance is null in scene.");
            }
        }

        public void Configure(Transform spawn, Collider2D solidBlocker = null)
        {
            secretAreaSpawn = spawn;
            solidBlockerCollider = solidBlocker;
        }

        private void HandleGameEventTriggered(string eventId)
        {
            if (eventId != "E09")
            {
                return;
            }

            if (CurrentRun != null)
            {
                CurrentRun.secretAreaOpened = true;
                CurrentRun.flags.Add(WorldDefinitionCatalog.FlagSecretAreaOpened);
            }

            ApplyLockVisual(true);
        }

        private void HandleAreaChanged(AreaId area)
        {
            bool unlocked = CurrentRun != null && CurrentRun.secretAreaOpened;
            if (unlocked != _isUnlockedVisual)
            {
                ApplyLockVisual(unlocked);
            }
        }

        private void ApplyLockVisual(bool unlocked)
        {
            _isUnlockedVisual = unlocked;

            if (solidBlockerCollider != null)
            {
                solidBlockerCollider.enabled = !unlocked;
            }

            if (doorRenderer != null)
            {
                doorRenderer.color = unlocked ? unlockedTint : lockedTint;
            }
        }
    }
}
