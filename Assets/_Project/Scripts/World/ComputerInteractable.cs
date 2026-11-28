using DeadlineRush.Core;
using DeadlineRush.Systems;
using DeadlineRush.UI;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Máy tính Phòng KTX (M4): mở ComputerUI để Code đồ án, đọc ATTEMPT và chọn Final Choice (23:50–23:59).
    /// </summary>
    public class ComputerInteractable : Interactable
    {
        public override string PromptText => "E — Dùng máy tính KTX";

        public override bool CanInteract(RunState state)
        {
            return state == null || state.currentArea == AreaId.Dorm;
        }

        public override void Interact()
        {
            RunState run = CurrentRun;
            if (run != null && (run.progress >= GameConfig.Attempt27ProgressMin || run.minute >= GameConfig.Attempt27MinuteMin))
            {
                ClueSystem.AddClue(run, ClueSystem.ClueAttemptData);
            }

            if (ComputerUI.Instance != null)
            {
                ComputerUI.Instance.OpenComputer();
            }
            else
            {
                Debug.LogWarning("[ComputerInteractable] ComputerUI.Instance is null in scene.");
            }
        }
    }
}
