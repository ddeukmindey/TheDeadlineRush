// ============================================================================
// UIInputHelper.cs — Tiện ích đọc Input System cho toàn bộ UI Controllers
// Tương thích activeInputHandler = 1 (Input System Package) và tránh xung đột phím Esc
// ============================================================================

using UnityEngine;
using UnityEngine.InputSystem;
using DeadlineRush.Core;

namespace DeadlineRush.UI
{
    /// <summary>
    /// Helper dùng chung cho lớp UI đọc phím từ Unity Input System và đồng bộ trạng thái phím Esc trong cùng frame.
    /// </summary>
    internal static class UIInputHelper
    {
        private static int _cancelConsumedFrame = -1;

        private static readonly (Key alpha, Key numpad, int digit)[] DigitKeyMap =
        {
            (Key.Digit0, Key.Numpad0, 0),
            (Key.Digit1, Key.Numpad1, 1),
            (Key.Digit2, Key.Numpad2, 2),
            (Key.Digit3, Key.Numpad3, 3),
            (Key.Digit4, Key.Numpad4, 4),
            (Key.Digit5, Key.Numpad5, 5),
            (Key.Digit6, Key.Numpad6, 6),
            (Key.Digit7, Key.Numpad7, 7),
            (Key.Digit8, Key.Numpad8, 8),
            (Key.Digit9, Key.Numpad9, 9)
        };

        /// <summary>Kiểm tra phím cụ thể vừa được nhấn trong frame hiện tại.</summary>
        public static bool IsKeyPressed(Key key)
        {
            Keyboard kb = Keyboard.current;
            return kb != null && kb[key].wasPressedThisFrame;
        }

        /// <summary>Điều hướng lên (W hoặc UpArrow).</summary>
        public static bool IsUpPressed()
        {
            Keyboard kb = Keyboard.current;
            return kb != null && (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame);
        }

        /// <summary>Điều hướng xuống (S hoặc DownArrow).</summary>
        public static bool IsDownPressed()
        {
            Keyboard kb = Keyboard.current;
            return kb != null && (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame);
        }

        /// <summary>Xác nhận lựa chọn (E, Enter, NumpadEnter, tùy chọn Space).</summary>
        public static bool IsConfirmPressed(bool includeSpace = false)
        {
            Keyboard kb = Keyboard.current;
            if (kb == null) return false;

            return kb.eKey.wasPressedThisFrame
                || kb.enterKey.wasPressedThisFrame
                || kb.numpadEnterKey.wasPressedThisFrame
                || (includeSpace && kb.spaceKey.wasPressedThisFrame);
        }

        /// <summary>Submit (Enter hoặc NumpadEnter).</summary>
        public static bool IsSubmitPressed()
        {
            Keyboard kb = Keyboard.current;
            return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
        }

        /// <summary>Phím Backspace.</summary>
        public static bool IsBackspacePressed()
        {
            Keyboard kb = Keyboard.current;
            return kb != null && kb.backspaceKey.wasPressedThisFrame;
        }

        /// <summary>Phím Escape vừa được nhấn.</summary>
        public static bool IsCancelPressed()
        {
            Keyboard kb = Keyboard.current;
            return kb != null && kb.escapeKey.wasPressedThisFrame;
        }

        /// <summary>Đánh dấu phím Esc đã được một Modal xử lý trong frame này để PauseMenu không bật đè.</summary>
        public static void ConsumeCancelThisFrame()
        {
            _cancelConsumedFrame = Time.frameCount;
        }

        /// <summary>Kiểm tra xem phím Esc đã bị Modal khác xử lý trong frame hiện tại chưa.</summary>
        public static bool WasCancelConsumedThisFrame()
        {
            return _cancelConsumedFrame == Time.frameCount;
        }

        /// <summary>Kiểm tra có phím số 0..9 (hàng trên hoặc Numpad) nào vừa được nhấn không.</summary>
        public static bool TryGetPressedDigit(out int digit)
        {
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                for (int i = 0; i < DigitKeyMap.Length; i++)
                {
                    var entry = DigitKeyMap[i];
                    if (kb[entry.alpha].wasPressedThisFrame || kb[entry.numpad].wasPressedThisFrame)
                    {
                        digit = entry.digit;
                        return true;
                    }
                }
            }

            digit = -1;
            return false;
        }

        /// <summary>Kiểm tra xem có bất kỳ UI Modal/Panel nào khác ngoài PauseMenu đang mở không.</summary>
        public static bool IsAnyGameplayModalOpen()
        {
            return (DialogueRunner.Instance != null && DialogueRunner.Instance.IsOpen)
                || (PhoneUI.Instance != null && PhoneUI.Instance.IsOpen)
                || (ComputerUI.Instance != null && ComputerUI.Instance.IsOpen)
                || (ActionConfirmModal.Instance != null && ActionConfirmModal.Instance.IsOpen)
                || (PasscodeKeypadUI.Instance != null && PasscodeKeypadUI.Instance.IsOpen)
                || (JournalUI.Instance != null && JournalUI.Instance.IsOpen)
                || (MemoryUI.Instance != null && MemoryUI.Instance.IsOpen)
                || (CluePopupUI.Instance != null && CluePopupUI.Instance.IsOpen);
        }

        /// <summary>Chỉ phát sự kiện đóng Modal khi không còn Modal hoặc PauseMenu nào khác đang mở.</summary>
        public static void RaiseModalClosedIfNoneRemaining()
        {
            bool pauseOpen = PauseMenuUI.Instance != null && PauseMenuUI.Instance.IsOpen;
            if (!pauseOpen && !IsAnyGameplayModalOpen())
            {
                EventBus.RaiseUIModalStateChanged(false);
            }
        }
    }
}
