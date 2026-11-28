using DeadlineRush.Core;
using DeadlineRush.Systems;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Giá sách Thư viện (M4): thực hiện hành động act_research (15', -5 Energy, +2 Stress, +5 Progress).
    /// Nếu thời gian >= 22:00 (240 phút), gắn cờ để EventDirector phát E08 trao clue_core_passcode (2728).
    /// </summary>
    public class LibraryBookshelfInteractable : Interactable
    {
        [SerializeField] private ActionDefinition researchActionDef;

        private bool _awaitingConfirm;

        public override string PromptText => "E — Tìm tài liệu / Khám phá giá sách";

        protected override void OnDisable()
        {
            base.OnDisable();
            UnsubscribeTimeListener();
        }

        public override bool CanInteract(RunState state)
        {
            return state == null || state.currentArea == AreaId.Library;
        }

        public override void Interact()
        {
            ActionDefinition def = researchActionDef != null
                ? researchActionDef
                : WorldDefinitionCatalog.GetOrCreateAction("act_research");

            if (ActionSystem.Instance == null || def == null)
            {
                return;
            }

            // Lắng nghe OnTimeChanged đúng 1 lần khi người chơi xác nhận hành động trên modal
            UnsubscribeTimeListener();
            _awaitingConfirm = true;
            EventBus.OnTimeChanged += HandleResearchConfirmedTimeChanged;

            ActionSystem.Instance.RequestPerform(def);
        }

        public void Configure(ActionDefinition asset)
        {
            researchActionDef = asset;
        }

        private void HandleResearchConfirmedTimeChanged(int minute, WorldPhase phase)
        {
            if (!_awaitingConfirm)
            {
                return;
            }

            UnsubscribeTimeListener();

            RunState run = CurrentRun;
            if (run != null && minute >= GameConfig.Phase3Start && !run.cluesThisRun.Contains(ClueSystem.CluePasscode))
            {
                // Đặt cờ ngay trong Bước 4 (TimeSystem.Advance) để Bước 8 (EventDirector.Evaluate) phát E08
                run.flags.Add(WorldDefinitionCatalog.FlagLibraryNightSearched);
            }
        }

        private void UnsubscribeTimeListener()
        {
            if (_awaitingConfirm)
            {
                _awaitingConfirm = false;
                EventBus.OnTimeChanged -= HandleResearchConfirmedTimeChanged;
            }
        }
    }
}
