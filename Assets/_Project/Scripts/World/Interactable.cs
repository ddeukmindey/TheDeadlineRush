using DeadlineRush.Core;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Lớp cơ sở trừu tượng cho mọi đối tượng tương tác trong thế giới 2D (M4).
    /// Phát hiện Player trong vùng Trigger2D, kiểm tra CanInteract(RunState),
    /// chỉ bật icon "E" khi trong tầm và đủ điều kiện.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public abstract class Interactable : MonoBehaviour
    {
        [Header("Interaction Prompt")]
        [SerializeField] private string promptText = "E — Tương tác";
        [SerializeField] private GameObject worldPromptIcon;
        [SerializeField] private float promptHeightOffset = 0.9f;

        private PlayerController _playerInRange;
        private Collider2D _triggerCollider;

        /// <summary>Nội dung hiển thị trên HUD khi đứng gần đối tượng.</summary>
        public virtual string PromptText => promptText;

        /// <summary>Player hiện đang đứng trong vùng Trigger hay không.</summary>
        public bool IsPlayerInRange => _playerInRange != null;

        protected RunState CurrentRun => GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;

        protected virtual void Awake()
        {
            _triggerCollider = GetComponent<Collider2D>();
            if (_triggerCollider != null)
            {
                _triggerCollider.isTrigger = true;
            }

            SetWorldPromptVisible(false);
        }

        protected virtual void OnDisable()
        {
            if (_playerInRange != null)
            {
                _playerInRange.UnregisterInteractable(this);
                _playerInRange = null;
            }

            SetWorldPromptVisible(false);
        }

        protected virtual void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = ResolvePlayer(other);
            if (player == null)
            {
                return;
            }

            _playerInRange = player;
            player.RegisterInteractable(this);
        }

        protected virtual void OnTriggerExit2D(Collider2D other)
        {
            PlayerController player = ResolvePlayer(other);
            if (player == null || player != _playerInRange)
            {
                return;
            }

            player.UnregisterInteractable(this);
            _playerInRange = null;
            SetWorldPromptVisible(false);
        }

        /// <summary>
        /// Bật/tắt icon "E" gắn trên đối tượng trong thế giới game.
        /// Được PlayerController gọi chỉ cho đối tượng gần nhất đủ điều kiện.
        /// </summary>
        public void SetWorldPromptVisible(bool visible)
        {
            if (worldPromptIcon != null)
            {
                worldPromptIcon.SetActive(visible);
                if (visible)
                {
                    worldPromptIcon.transform.localPosition = new Vector3(0f, promptHeightOffset, 0f);
                }
            }
        }

        /// <summary>
        /// Kiểm tra xem hiện tại người chơi có thể tương tác với đối tượng hay không.
        /// </summary>
        public abstract bool CanInteract(RunState state);

        /// <summary>
        /// Thực thi logic tương tác khi người chơi nhấn phím E.
        /// </summary>
        public abstract void Interact();

        protected static PlayerController ResolvePlayer(Collider2D other)
        {
            if (other == null)
            {
                return null;
            }

            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null)
            {
                player = other.GetComponentInParent<PlayerController>();
            }

            return player;
        }

        protected void ConfigurePromptIcon(GameObject iconObj)
        {
            worldPromptIcon = iconObj;
            SetWorldPromptVisible(false);
        }
    }
}
