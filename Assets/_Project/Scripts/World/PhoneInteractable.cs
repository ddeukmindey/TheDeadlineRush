using DeadlineRush.Core;
using DeadlineRush.Systems;
using DeadlineRush.UI;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Điện thoại trong Phòng KTX (M4 / E02).
    /// Cho phép kiểm tra trạng thái tin nhắn và kích hoạt PhoneUI nếu cần.
    /// </summary>
    public class PhoneInteractable : Interactable
    {
        public override string PromptText
        {
            get
            {
                RunState run = CurrentRun;
                if (run != null && run.flags.Contains("flag_phone_alert_red"))
                {
                    return "<color=#FF3B30>E — Kiểm tra điện thoại (Có thông báo!)</color>";
                }
                return "E — Kiểm tra điện thoại";
            }
        }

        public override bool CanInteract(RunState state)
        {
            return state == null || state.currentArea == AreaId.Dorm;
        }

        public override void Interact()
        {
            RunState run = CurrentRun;
            if (run != null)
            {
                run.flags.Remove("flag_phone_alert_red");
                run.flags.Remove("flag_must_check_phone");
            }
            if (run != null && run.firedEvents.Contains("E02"))
            {
                bool hasChosen = run.flags.Contains(PhoneUI.FlagDelete)
                                 || run.flags.Contains(PhoneUI.FlagReply)
                                 || run.flags.Contains(PhoneUI.FlagInvestigate);

                if (!hasChosen && PhoneUI.Instance != null)
                {
                    PhoneUI.Instance.OpenMysteryMessage();
                    return;
                }

                if (run.flags.Contains(PhoneUI.FlagInvestigate))
                {
                    ClueSystem.AddClue(run, ClueSystem.ClueMinor06);
                    EventBus.RaiseDialogueRequested("phone_investigate", false);
                    return;
                }

                if (run.flags.Contains(PhoneUI.FlagReply))
                {
                    EventBus.RaiseDialogueRequested("phone_reply", false);
                    return;
                }

                HUDController.Instance?.ShowToast("Tin nhắn bí ẩn đã được xử lý.");
                return;
            }

            HUDController.Instance?.ShowToast("Điện thoại hiện không có thông báo mới.");
        }
    }
}
