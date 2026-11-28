using DeadlineRush.Core;
using DeadlineRush.Systems;
using DeadlineRush.UI;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Máy tính Phòng Lab (M4): kiểm tra nhật ký hệ thống (clue_minor_error_log),
    /// mở khóa dữ liệu ATTEMPT (clue_core_attempt_data khi progress >= 70 hoặc minute >= 240)
    /// và truy cập trình đọc ATTEMPT trên ComputerUI.
    /// </summary>
    public class LabComputerInteractable : Interactable
    {
        [SerializeField] private ActionDefinition exploreLabActionDef;

        private bool _awaitingConfirm;

        public override string PromptText => "E — Kiểm tra máy tính Phòng Lab";

        protected override void OnDisable()
        {
            base.OnDisable();
            UnsubscribeTimeListener();
        }

        public override bool CanInteract(RunState state)
        {
            return state == null || state.currentArea == AreaId.Lab;
        }

        public override void Interact()
        {
            RunState run = CurrentRun;
            if (run == null)
            {
                ComputerUI.Instance?.OpenComputer();
                return;
            }

            bool needsExplore = !run.cluesThisRun.Contains(ClueSystem.ClueMinor03)
                                || (run.flags.Contains(PhoneUI.FlagInvestigate)
                                    && !run.cluesThisRun.Contains(ClueSystem.ClueMinor06));

            if (needsExplore && ActionSystem.Instance != null)
            {
                ActionDefinition def = exploreLabActionDef != null
                    ? exploreLabActionDef
                    : WorldDefinitionCatalog.GetOrCreateAction("act_explore_lab");

                UnsubscribeTimeListener();
                _awaitingConfirm = true;
                EventBus.OnTimeChanged += HandleLabExploredTimeChanged;

                ActionSystem.Instance.RequestPerform(def);
                return;
            }

            GrantAttemptClueIfEligible(run);
            ComputerUI.Instance?.OpenComputer();
        }

        public void Configure(ActionDefinition asset)
        {
            exploreLabActionDef = asset;
        }

        private void HandleLabExploredTimeChanged(int minute, WorldPhase phase)
        {
            if (!_awaitingConfirm)
            {
                return;
            }

            UnsubscribeTimeListener();

            RunState run = CurrentRun;
            if (run == null)
            {
                return;
            }

            ClueSystem.AddClue(run, ClueSystem.ClueMinor03);

            if (run.flags.Contains(PhoneUI.FlagInvestigate))
            {
                ClueSystem.AddClue(run, ClueSystem.ClueMinor06);
            }

            GrantAttemptClueIfEligible(run);
        }

        private static void GrantAttemptClueIfEligible(RunState run)
        {
            if (run.progress >= GameConfig.Attempt27ProgressMin || run.minute >= GameConfig.Attempt27MinuteMin)
            {
                ClueSystem.AddClue(run, ClueSystem.ClueAttemptData);
            }
        }

        private void UnsubscribeTimeListener()
        {
            if (_awaitingConfirm)
            {
                _awaitingConfirm = false;
                EventBus.OnTimeChanged -= HandleLabExploredTimeChanged;
            }
        }
    }
}
