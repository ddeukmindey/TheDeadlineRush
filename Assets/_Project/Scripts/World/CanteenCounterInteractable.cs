using DeadlineRush.Core;
using DeadlineRush.Systems;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Quầy Căn tin (M4): thực hiện hành động act_eat (15', +20 Energy, -5 Stress).
    /// Sau 22:00 (Phase 3+) cũng hiển thị đoạn hội thoại quan sát quầy căn tin vắng tanh.
    /// </summary>
    public class CanteenCounterInteractable : Interactable
    {
        [SerializeField] private ActionDefinition eatActionDef;

        private bool _awaitingConfirm;

        public override string PromptText => "E — Ăn uống tại Căn tin";

        protected override void OnDisable()
        {
            base.OnDisable();
            UnsubscribeTimeListener();
        }

        public override bool CanInteract(RunState state)
        {
            return state == null || state.currentArea == AreaId.Canteen;
        }

        public override void Interact()
        {
            ActionDefinition def = eatActionDef != null
                ? eatActionDef
                : WorldDefinitionCatalog.GetOrCreateAction("act_eat");

            if (ActionSystem.Instance == null || def == null)
            {
                return;
            }

            UnsubscribeTimeListener();
            _awaitingConfirm = true;
            EventBus.OnTimeChanged += HandleEatConfirmedTimeChanged;

            ActionSystem.Instance.RequestPerform(def);
        }

        public void Configure(ActionDefinition asset)
        {
            eatActionDef = asset;
        }

        private void HandleEatConfirmedTimeChanged(int minute, WorldPhase phase)
        {
            if (!_awaitingConfirm)
            {
                return;
            }

            UnsubscribeTimeListener();
            EventBus.RaiseDialogueRequested("canteen_talk", false);
        }

        private void UnsubscribeTimeListener()
        {
            if (_awaitingConfirm)
            {
                _awaitingConfirm = false;
                EventBus.OnTimeChanged -= HandleEatConfirmedTimeChanged;
            }
        }
    }
}
