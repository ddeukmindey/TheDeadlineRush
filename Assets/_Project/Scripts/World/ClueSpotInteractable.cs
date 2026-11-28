using DeadlineRush.Core;
using DeadlineRush.Systems;
using DeadlineRush.UI;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Điểm khám phá / nhặt Clue phụ (hoặc kiểm tra bất thường E01) trong thế giới (M4, M8).
    /// </summary>
    public class ClueSpotInteractable : Interactable
    {
        [Header("Clue Config")]
        [SerializeField] private string clueId = ClueSystem.ClueMinor01;
        [SerializeField] private AreaId requiredArea = AreaId.Dorm;
        [SerializeField] private bool requiresArea = true;
        [SerializeField] private bool consumeTimeAction = true;
        [SerializeField] private int stressDeltaOnInspect;
        [SerializeField] private string dialogueGroupId;
        [SerializeField] private string alreadyInspectedMessage = "Bạn đã kiểm tra khu vực này rồi.";

        private bool _awaitingConfirm;

        public override bool CanInteract(RunState state)
        {
            if (state == null)
            {
                return true;
            }

            if (requiresArea && state.currentArea != requiredArea)
            {
                return false;
            }

            return !state.cluesThisRun.Contains(clueId);
        }

        public override void Interact()
        {
            RunState run = CurrentRun;
            if (run == null)
            {
                return;
            }

            if (run.cluesThisRun.Contains(clueId))
            {
                HUDController.Instance?.ShowToast(alreadyInspectedMessage);
                return;
            }

            if (consumeTimeAction && ActionSystem.Instance != null)
            {
                ActionDefinition def = WorldDefinitionCatalog.GetOrCreateAction("act_explore");
                UnsubscribeTimeListener();
                _awaitingConfirm = true;
                EventBus.OnTimeChanged += HandleExploreConfirmed;
                ActionSystem.Instance.RequestPerform(def);
                return;
            }

            CompleteInspection(run);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            UnsubscribeTimeListener();
        }

        public void Configure(
            string targetClueId,
            AreaId area,
            bool useTimeAction = true,
            int extraStress = 0,
            string dialogueGroup = null)
        {
            clueId = targetClueId;
            requiredArea = area;
            requiresArea = true;
            consumeTimeAction = useTimeAction;
            stressDeltaOnInspect = extraStress;
            dialogueGroupId = dialogueGroup;
        }

        private void HandleExploreConfirmed(int minute, WorldPhase phase)
        {
            if (!_awaitingConfirm)
            {
                return;
            }

            UnsubscribeTimeListener();
            if (CurrentRun != null)
            {
                CompleteInspection(CurrentRun);
            }
        }

        private void CompleteInspection(RunState run)
        {
            if (stressDeltaOnInspect != 0)
            {
                bool alive = StatsSystem.ApplyDelta(run, 0, stressDeltaOnInspect, 0);
                if (!alive)
                {
                    return;
                }
            }

            ClueSystem.AddClue(run, clueId);

            if (!string.IsNullOrEmpty(dialogueGroupId))
            {
                EventBus.RaiseDialogueRequested(dialogueGroupId, false);
            }
        }

        private void UnsubscribeTimeListener()
        {
            if (_awaitingConfirm)
            {
                _awaitingConfirm = false;
                EventBus.OnTimeChanged -= HandleExploreConfirmed;
            }
        }
    }
}
