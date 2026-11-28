using DeadlineRush.Core;
using DeadlineRush.Systems;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Điều khiển NPC bạn cùng nhóm ở Căn tin / Hành lang (M8, TC-WLD-05).
    /// - Bình thường ở Phase 1–2 (< 22:00).
    /// - Chuyển sang trạng thái thoại lệch khi progress >= 70 (hoặc stress >= 50 / E03).
    /// - Biến mất hoàn toàn khi sang Phase 3 (>= 22:00 / minute >= 240).
    /// </summary>
    public class NPCController : Interactable
    {
        private const string FlagNormalTalkBonus = "flag_npc_normal_stress_relief";

        [Header("NPC Config")]
        [SerializeField] private AreaId npcArea = AreaId.Canteen;
        [SerializeField] private string dialogueGroupId = "npc_roommate";
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Collider2D npcCollider;
        [SerializeField] private SpriteRenderer spriteRenderer;

        [Header("Visual States")]
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color distortedColor = new Color(0.62f, 0.68f, 0.85f, 1f);

        private bool _isVanished;
        private bool _isDistorted;

        public bool IsVanished => _isVanished;
        public bool IsDistorted => _isDistorted;

        public override string PromptText => _isDistorted
            ? "E — Nói chuyện với bạn cùng nhóm (...)"
            : "E — Nói chuyện với bạn cùng nhóm";

        protected override void Awake()
        {
            base.Awake();
            if (npcCollider == null)
            {
                npcCollider = GetComponent<Collider2D>();
            }

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            if (visualRoot == null && spriteRenderer != null)
            {
                visualRoot = spriteRenderer.gameObject;
            }
        }

        private void OnEnable()
        {
            EventBus.OnTimeChanged += HandleTimeChanged;
            EventBus.OnStatsChanged += HandleStatsChanged;
            EventBus.OnGameEventTriggered += HandleGameEventTriggered;
            EventBus.OnAreaChanged += HandleAreaChanged;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EventBus.OnTimeChanged -= HandleTimeChanged;
            EventBus.OnStatsChanged -= HandleStatsChanged;
            EventBus.OnGameEventTriggered -= HandleGameEventTriggered;
            EventBus.OnAreaChanged -= HandleAreaChanged;
        }

        private void Start()
        {
            SyncWithRunState();
        }

        public override bool CanInteract(RunState state)
        {
            if (_isVanished)
            {
                return false;
            }

            return state == null || state.currentArea == npcArea;
        }

        public override void Interact()
        {
            if (_isVanished)
            {
                return;
            }

            RunState run = CurrentRun;
            if (run != null)
            {
                if (_isDistorted)
                {
                    ClueSystem.AddClue(run, ClueSystem.ClueMinor04);
                }
                else if (!run.flags.Contains(FlagNormalTalkBonus))
                {
                    // Hội thoại NPC thường: Stress -2 (chỉ áp dụng 1 lần để tránh spam)
                    run.flags.Add(FlagNormalTalkBonus);
                    StatsSystem.ApplyDelta(run, 0, -2, 0);
                }
            }

            EventBus.RaiseDialogueRequested(dialogueGroupId, false);
        }

        private void HandleTimeChanged(int minute, WorldPhase phase)
        {
            UpdateVisibility(phase);
        }

        private void HandleStatsChanged(int energy, int stress, int progress)
        {
            UpdateDistortedState(progress, stress);
        }

        private void HandleGameEventTriggered(string eventId)
        {
            if (eventId == "E03")
            {
                _isDistorted = true;
                ApplyVisualTint();
            }
        }

        private void HandleAreaChanged(AreaId area)
        {
            SyncWithRunState();
        }

        private void SyncWithRunState()
        {
            RunState run = CurrentRun;
            if (run == null)
            {
                UpdateVisibility(WorldPhase.Phase1_18_20);
                _isDistorted = false;
                ApplyVisualTint();
                return;
            }

            UpdateVisibility(GameConfig.GetPhase(run.minute));
            UpdateDistortedState(run.progress, run.stress);
        }

        private void UpdateVisibility(WorldPhase phase)
        {
            // Biến mất hoàn toàn khi sang Phase 3 (>= 22:00)
            bool shouldVanish = phase >= WorldPhase.Phase3_22_23;
            if (shouldVanish == _isVanished)
            {
                return;
            }

            _isVanished = shouldVanish;

            if (visualRoot != null && visualRoot != gameObject)
            {
                visualRoot.SetActive(!_isVanished);
            }
            else if (spriteRenderer != null)
            {
                spriteRenderer.enabled = !_isVanished;
            }

            if (npcCollider != null)
            {
                npcCollider.enabled = !_isVanished;
            }

            if (_isVanished)
            {
                SetWorldPromptVisible(false);
            }
        }

        private void UpdateDistortedState(int progress, int stress)
        {
            RunState run = CurrentRun;
            bool eventFired = run != null && run.firedEvents.Contains("E03");
            _isDistorted = progress >= 70 || stress >= 50 || eventFired;
            ApplyVisualTint();
        }

        private void ApplyVisualTint()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = _isDistorted ? distortedColor : normalColor;
            }
        }
    }
}
