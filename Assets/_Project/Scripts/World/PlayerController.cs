using System.Collections.Generic;
using DeadlineRush.Core;
using DeadlineRush.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DeadlineRush.World
{
    /// <summary>
    /// Điều khiển nhân vật 2D top-down 4 hướng (WASD / Arrow Keys) bằng Rigidbody2D (M4).
    /// Tự động giảm tốc còn x0.6 khi Energy <= 24 và khóa di chuyển khi UI Modal đang mở.
    /// Quản lý đối tượng Interactable gần nhất để hiển thị đúng 1 prompt "E".
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Movement")]
        [SerializeField] private float baseMoveSpeed = 4.5f;

        [Header("Visuals (Optional)")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private Sprite idleDownSprite;
        [SerializeField] private Sprite idleLeftSprite;
        [SerializeField] private Sprite idleRightSprite;
        [SerializeField] private Sprite idleUpSprite;

        private Rigidbody2D _rb;
        private Vector2 _moveInput;
        private Vector2 _manualTestInput;
        private bool _hasManualTestInput;
        private Vector2 _facingDirection = Vector2.down;

        private bool _isExhausted;
        private bool _isModalOpen;
        private bool _isGameEnded;

        private readonly List<Interactable> _nearbyInteractables = new List<Interactable>();
        private Interactable _focusedInteractable;

        private static readonly int AnimMoveX = Animator.StringToHash("MoveX");
        private static readonly int AnimMoveY = Animator.StringToHash("MoveY");
        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");

        /// <summary>Vận tốc di chuyển hiện tại đã tính hệ số kiệt sức.</summary>
        public float CurrentSpeed => _isExhausted
            ? baseMoveSpeed * GameConfig.LowEnergySpeedMultiplier
            : baseMoveSpeed;

        /// <summary>Nhân vật có đang trong trạng thái kiệt sức (Energy <= 24) không.</summary>
        public bool IsExhausted => _isExhausted;

        /// <summary>Nhân vật có đang bị khóa di chuyển do Modal hoặc kết thúc game không.</summary>
        public bool IsMovementLocked => _isModalOpen || _isGameEnded;

        /// <summary>Đối tượng Interactable đang được ưu tiên chọn.</summary>
        public Interactable FocusedInteractable => _focusedInteractable;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }
        }

        private void OnEnable()
        {
            EventBus.OnStatsChanged += HandleStatsChanged;
            EventBus.OnUIModalStateChanged += HandleUIModalStateChanged;
            EventBus.OnGameEnded += HandleGameEnded;
        }

        private void OnDisable()
        {
            EventBus.OnStatsChanged -= HandleStatsChanged;
            EventBus.OnUIModalStateChanged -= HandleUIModalStateChanged;
            EventBus.OnGameEnded -= HandleGameEnded;
        }

        private void Start()
        {
            if (GameManager.Instance != null && GameManager.Instance.CurrentRun != null)
            {
                _isExhausted = GameManager.Instance.CurrentRun.energy <= GameConfig.LowEnergyThreshold;
            }
        }

        private void Update()
        {
            if (IsMovementLocked)
            {
                _moveInput = Vector2.zero;
                UpdateVisuals(Vector2.zero);
                ClearFocusedInteractable();
                return;
            }

            _moveInput = ReadMovementInput();
            if (_moveInput.sqrMagnitude > 0.001f)
            {
                _facingDirection = GetCardinalDirection(_moveInput);
            }

            UpdateVisuals(_moveInput);
            UpdateFocusedInteractable();

            if (WasInteractPressedThisFrame() && _focusedInteractable != null)
            {
                _focusedInteractable.Interact();
            }
        }

        private void FixedUpdate()
        {
            if (_rb == null)
            {
                return;
            }

            if (IsMovementLocked)
            {
                _rb.linearVelocity = Vector2.zero;
                return;
            }

            _rb.linearVelocity = _moveInput * CurrentSpeed;
        }

        /// <summary>
        /// Cho phép test hoặc script khác truyền vector di chuyển giả lập.
        /// </summary>
        public void SetMoveInput(Vector2 input)
        {
            _manualTestInput = Vector2.ClampMagnitude(input, 1f);
            _hasManualTestInput = _manualTestInput.sqrMagnitude > 0.0001f;
        }

        /// <summary>
        /// Đặt trạng thái khóa di chuyển (khi reset run hoặc mở modal).
        /// </summary>
        public void ResetForNewRun()
        {
            _isGameEnded = false;
            _isModalOpen = false;
            _isExhausted = false;
            _moveInput = Vector2.zero;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        public void RegisterInteractable(Interactable interactable)
        {
            if (interactable != null && !_nearbyInteractables.Contains(interactable))
            {
                _nearbyInteractables.Add(interactable);
            }
        }

        public void UnregisterInteractable(Interactable interactable)
        {
            if (interactable == null)
            {
                return;
            }

            _nearbyInteractables.Remove(interactable);
            if (_focusedInteractable == interactable)
            {
                _focusedInteractable.SetWorldPromptVisible(false);
                _focusedInteractable = null;
                HUDController.Instance?.HideInteractionPrompt();
            }
        }

        private void HandleStatsChanged(int energy, int stress, int progress)
        {
            _isExhausted = energy <= GameConfig.LowEnergyThreshold;
            if (energy > 0 && GameManager.Instance != null && GameManager.Instance.CurrentGameState == GameState.Playing)
            {
                _isGameEnded = false;
            }
        }

        private void HandleUIModalStateChanged(bool isOpen)
        {
            _isModalOpen = isOpen;
            if (isOpen && _rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
        }

        private void HandleGameEnded(EndingType ending)
        {
            _isGameEnded = true;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
            }
            ClearFocusedInteractable();
        }

        private Vector2 ReadMovementInput()
        {
            if (_hasManualTestInput)
            {
                return _manualTestInput;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return Vector2.zero;
            }

            float x = 0f;
            float y = 0f;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) y -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) y += 1f;

            Vector2 dir = new Vector2(x, y);
            return dir.sqrMagnitude > 1f ? dir.normalized : dir;
        }

        private static bool WasInteractPressedThisFrame()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.eKey.wasPressedThisFrame;
        }

        private void UpdateFocusedInteractable()
        {
            RunState state = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            Interactable best = null;
            float bestDistSq = float.MaxValue;

            for (int i = _nearbyInteractables.Count - 1; i >= 0; i--)
            {
                Interactable item = _nearbyInteractables[i];
                if (item == null || !item.gameObject.activeInHierarchy)
                {
                    _nearbyInteractables.RemoveAt(i);
                    continue;
                }

                if (!item.CanInteract(state))
                {
                    item.SetWorldPromptVisible(false);
                    continue;
                }

                float distSq = (item.transform.position - transform.position).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = item;
                }
            }

            if (_focusedInteractable != null && _focusedInteractable != best)
            {
                _focusedInteractable.SetWorldPromptVisible(false);
            }

            _focusedInteractable = best;

            if (_focusedInteractable != null)
            {
                _focusedInteractable.SetWorldPromptVisible(true);
                HUDController.Instance?.ShowInteractionPrompt(_focusedInteractable.PromptText);
            }
            else
            {
                HUDController.Instance?.HideInteractionPrompt();
            }
        }

        private void ClearFocusedInteractable()
        {
            if (_focusedInteractable != null)
            {
                _focusedInteractable.SetWorldPromptVisible(false);
                _focusedInteractable = null;
            }

            HUDController.Instance?.HideInteractionPrompt();
        }

        private void UpdateVisuals(Vector2 move)
        {
            bool isMoving = move.sqrMagnitude > 0.001f;

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat(AnimMoveX, _facingDirection.x);
                animator.SetFloat(AnimMoveY, _facingDirection.y);
                animator.SetBool(AnimIsMoving, isMoving);
                return;
            }

            if (spriteRenderer == null)
            {
                return;
            }

            if (Mathf.Abs(_facingDirection.x) > Mathf.Abs(_facingDirection.y))
            {
                if (_facingDirection.x < 0f && idleLeftSprite != null)
                {
                    spriteRenderer.sprite = idleLeftSprite;
                }
                else if (_facingDirection.x > 0f && idleRightSprite != null)
                {
                    spriteRenderer.sprite = idleRightSprite;
                }
            }
            else
            {
                if (_facingDirection.y > 0f && idleUpSprite != null)
                {
                    spriteRenderer.sprite = idleUpSprite;
                }
                else if (idleDownSprite != null)
                {
                    spriteRenderer.sprite = idleDownSprite;
                }
            }
        }

        private static Vector2 GetCardinalDirection(Vector2 v)
        {
            if (Mathf.Abs(v.x) >= Mathf.Abs(v.y))
            {
                return new Vector2(Mathf.Sign(v.x), 0f);
            }

            return new Vector2(0f, Mathf.Sign(v.y));
        }

        /// <summary>
        /// Gán bộ 4 sprite đứng yên theo hướng (dùng bởi WorldSceneBuilder / Prefab).
        /// </summary>
        public void SetDirectionalSprites(Sprite down, Sprite left, Sprite right, Sprite up)
        {
            idleDownSprite = down;
            idleLeftSprite = left;
            idleRightSprite = right;
            idleUpSprite = up;
        }
    }
}
