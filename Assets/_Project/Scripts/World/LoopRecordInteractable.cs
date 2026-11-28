using DeadlineRush.Core;
using DeadlineRush.Systems;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Bản ghi vòng lặp trong Khu vực bí mật (M4): trao clue_core_loop_record và kích hoạt thoại secret_room.
    /// </summary>
    public class LoopRecordInteractable : Interactable
    {
        public override string PromptText => "E — Đọc Bản ghi vòng lặp";

        public override bool CanInteract(RunState state)
        {
            return state == null || (state.currentArea == AreaId.SecretArea && state.secretAreaOpened);
        }

        public override void Interact()
        {
            RunState run = CurrentRun;
            if (run != null)
            {
                ClueSystem.AddClue(run, ClueSystem.ClueLoopRecord);
            }

            EventBus.RaiseDialogueRequested("secret_room", false);
        }
    }
}
