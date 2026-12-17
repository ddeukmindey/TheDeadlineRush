// ============================================================================
// HUDController.cs — Bộ điều khiển giao diện HUD chính trong gameplay (M10)
// Đồng hồ, Energy (cảnh báo <= 24), Stress (viền đỏ >= 81), Progress, Prompt 'E', Toast
// ============================================================================

using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DeadlineRush.Core;

namespace DeadlineRush.UI
{
    /// <summary>
    /// Điều khiển hiển thị thanh trạng thái thời gian thực trong gameplay.
    /// Không bao giờ can thiệp trực tiếp vào RunState; chỉ đăng ký lắng nghe EventBus.
    /// </summary>
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Time & Clock")]
        [SerializeField] private TextMeshProUGUI clockText;

        [Header("Area / Room Display")]
        [SerializeField] private TextMeshProUGUI roomNameText;

        [Header("Project Progress")]
        [SerializeField] private Slider progressSlider;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private TextMeshProUGUI progressText;

        [Header("Energy System")]
        [SerializeField] private Slider energySlider;
        [SerializeField] private TextMeshProUGUI energyText;
        [SerializeField] private GameObject exhaustedWarningObj; // Cảnh báo "Bạn đang kiệt sức" khi <= 24
        [SerializeField] private Image energyFillImage;

        [Header("Stress System")]
        [SerializeField] private Slider stressSlider;
        [SerializeField] private TextMeshProUGUI stressText;
        [SerializeField] private GameObject stressRedBorderObj; // Viền đỏ cảnh báo khi >= 81
        [SerializeField] private Image stressFillImage;

        [Header("Interaction & Toast")]
        [SerializeField] private GameObject interactionPromptObj;
        [SerializeField] private TextMeshProUGUI interactionPromptText;
        [SerializeField] private GameObject toastPanelObj;
        [SerializeField] private TextMeshProUGUI toastText;

        // Màu cảnh báo theo giờ
        private static readonly Color ColorNormalTime = Color.white;
        private static readonly Color ColorWarn22 = new Color(0.95f, 0.77f, 0.06f); // Vàng (< 2 giờ)
        private static readonly Color ColorWarn23 = new Color(0.90f, 0.49f, 0.13f); // Cam (< 1 giờ)
        private static readonly Color ColorWarn2330 = new Color(0.91f, 0.30f, 0.24f); // Đỏ (< 30 phút)

        private Coroutine _toastCoroutine;
        private Coroutine _exhaustedBlinkCoroutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            ResolveStatusBarReferences();

            HideInteractionPrompt();
            if (toastPanelObj != null) toastPanelObj.SetActive(false);
            if (exhaustedWarningObj != null) exhaustedWarningObj.SetActive(false);
            if (stressRedBorderObj != null) stressRedBorderObj.SetActive(false);

            LockDisplaySlider(progressSlider);
            LockDisplaySlider(energySlider);
            LockDisplaySlider(stressSlider);
        }

        private static void LockDisplaySlider(Slider slider)
        {
            if (slider == null) return;
            slider.interactable = false;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
        }

        private void Start()
        {
            RunState run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            if (run != null)
            {
                HandleStatsChanged(run.energy, run.stress, run.progress);
                HandleTimeChanged(run.minute, GameConfig.GetPhase(run.minute));
            }

            AreaId initialArea = run != null ? run.currentArea : AreaId.Dorm;
            HandleAreaChanged(initialArea);
        }

        private void OnEnable()
        {
            EventBus.OnTimeChanged += HandleTimeChanged;
            EventBus.OnStatsChanged += HandleStatsChanged;
            EventBus.OnAreaChanged += HandleAreaChanged;
            EventBus.OnClueAdded += HandleClueAdded;
            EventBus.OnGameEventTriggered += HandleGameEventTriggered;
        }

        private void OnDisable()
        {
            EventBus.OnTimeChanged -= HandleTimeChanged;
            EventBus.OnStatsChanged -= HandleStatsChanged;
            EventBus.OnAreaChanged -= HandleAreaChanged;
            EventBus.OnClueAdded -= HandleClueAdded;
            EventBus.OnGameEventTriggered -= HandleGameEventTriggered;
        }

        // ─── Cập nhật Tên Phòng ───────────────────────────────────────────
        private void HandleAreaChanged(AreaId area)
        {
            string areaName = GetAreaDisplayName(area);
            if (roomNameText != null)
            {
                roomNameText.text = areaName;
            }

            ShowToast($"Địa điểm: {areaName}");
        }

        private static string GetAreaDisplayName(AreaId area)
        {
            switch (area)
            {
                case AreaId.Dorm:       return "Phòng KTX";
                case AreaId.Hallway:    return "Hành lang";
                case AreaId.Library:    return "Thư viện";
                case AreaId.Lab:        return "Phòng Lab";
                case AreaId.Canteen:    return "Căn tin";
                case AreaId.SecretArea: return "Khu vực bí mật";
                default:                return area.ToString();
            }
        }

        // ─── Cập nhật Thời gian ───────────────────────────────────────────
        private void HandleTimeChanged(int minute, WorldPhase phase)
        {
            int totalMin = Mathf.Clamp(minute, 0, GameConfig.MaxMinutes);
            int hour = 18 + totalMin / 60;
            int min = totalMin % 60;
            string timeString = $"{hour:00}:{min:00}";

            if (clockText != null)
            {
                clockText.text = timeString;

                // Đổi màu cảnh báo đồng hồ theo 3 mốc quan trọng
                if (totalMin >= 330) // >= 23:30 (còn < 30 phút)
                {
                    clockText.color = ColorWarn2330;
                }
                else if (totalMin >= 300) // >= 23:00 (còn < 1 giờ)
                {
                    clockText.color = ColorWarn23;
                }
                else if (totalMin >= 240) // >= 22:00 (còn < 2 giờ)
                {
                    clockText.color = ColorWarn22;
                }
                else
                {
                    clockText.color = ColorNormalTime;
                }
            }
        }

        // ─── Cập nhật Chỉ số ──────────────────────────────────────────────
        private void HandleStatsChanged(int energy, int stress, int progress)
        {
            // Progress
            if (progressSlider != null) progressSlider.value = Mathf.Clamp(progress, 0, GameConfig.MaxStat);
            SetFillAmount(progressFillImage, progress);
            if (progressText != null) progressText.text = $"{progress}%";

            // Energy
            if (energySlider != null) energySlider.value = Mathf.Clamp(energy, 0, GameConfig.MaxStat);
            SetFillAmount(energyFillImage, energy);
            if (energyText != null) energyText.text = $"{energy}";

            // Quy tắc Energy <= 24: nhấp nháy + cảnh báo kiệt sức
            bool isExhausted = energy <= GameConfig.EnergyLowThreshold;
            if (exhaustedWarningObj != null)
            {
                exhaustedWarningObj.SetActive(isExhausted);
            }
            if (isExhausted)
            {
                if (_exhaustedBlinkCoroutine == null)
                    _exhaustedBlinkCoroutine = StartCoroutine(BlinkEnergyWarningRoutine());
            }
            else
            {
                if (_exhaustedBlinkCoroutine != null)
                {
                    StopCoroutine(_exhaustedBlinkCoroutine);
                    _exhaustedBlinkCoroutine = null;
                }
                if (energyFillImage != null) energyFillImage.color = Color.green;
            }

            // Stress
            if (stressSlider != null) stressSlider.value = Mathf.Clamp(stress, 0, GameConfig.MaxStat);
            SetFillAmount(stressFillImage, stress);
            if (stressText != null) stressText.text = $"{stress}";

            // Quy tắc Stress >= 81: viền đỏ cảnh báo
            bool isHighStress = stress >= GameConfig.StressHighThreshold;
            if (stressRedBorderObj != null)
            {
                stressRedBorderObj.SetActive(isHighStress);
            }
            if (stressFillImage != null)
            {
                stressFillImage.color = isHighStress ? Color.red : Color.yellow;
            }
        }

        private void ResolveStatusBarReferences()
        {
            if (progressFillImage == null)
            {
                progressFillImage = FindImage("PogressBar", "ProgressBar");
            }

            if (energyFillImage == null)
            {
                energyFillImage = FindImage("EnergyBar");
            }

            if (stressFillImage == null)
            {
                stressFillImage = FindImage("StressBar");
            }

            if (progressFillImage == null)
            {
                Debug.LogWarning("[HUDController] Progress fill image was not found.", this);
            }
        }

        private Image FindImage(params string[] objectNames)
        {
            Transform[] descendants = GetComponentsInChildren<Transform>(true);
            foreach (string objectName in objectNames)
            {
                foreach (Transform descendant in descendants)
                {
                    if (descendant.name != objectName) continue;

                    Image image = descendant.GetComponent<Image>();
                    if (image != null) return image;
                }
            }

            return null;
        }

        private static void SetFillAmount(Image fillImage, int value)
        {
            if (fillImage != null)
            {
                fillImage.fillAmount = Mathf.Clamp01(value / (float)GameConfig.MaxStat);
            }
        }

        private IEnumerator BlinkEnergyWarningRoutine()
        {
            while (true)
            {
                if (energyFillImage != null) energyFillImage.color = Color.red;
                yield return new WaitForSeconds(0.4f);
                if (energyFillImage != null) energyFillImage.color = new Color(0.8f, 0.2f, 0.2f, 0.3f);
                yield return new WaitForSeconds(0.4f);
            }
        }

        // ─── Lời nhắc tương tác 'E' ──────────────────────────────────────
        public void ShowInteractionPrompt(string customText = "E — Tương tác")
        {
            if (interactionPromptObj != null) interactionPromptObj.SetActive(true);
            if (interactionPromptText != null) interactionPromptText.text = customText;
        }

        public void HideInteractionPrompt()
        {
            if (interactionPromptObj != null) interactionPromptObj.SetActive(false);
        }

        // ─── Toast Notifications ──────────────────────────────────────────
        private void HandleClueAdded(string clueId, bool isCore)
        {
            var clue = ContentDataProvider.GetClue(clueId);
            string title = clue != null ? clue.title : clueId;
            string typeStr = isCore ? "[MANH MỐI CỐT LÕI]" : "[Manh mối phụ]";
            ShowToast($"{typeStr} Đã tìm thấy: {title}!");
        }

        private void HandleGameEventTriggered(string eventId)
        {
            if (eventId == "E01") ShowToast("⚠️ Có gì đó vừa thay đổi vị trí trong phòng...");
            else if (eventId == "E04") ShowToast("⚠️ Tiếng gõ cửa vang lên từ phía cuối hành lang...");
            else if (eventId == "E07") ShowToast("⚠️ PROJECT COMPLETED — SUBMISSION SUCCESSFUL!");
            else if (eventId == "E11") ShowToast("⏰ Thời gian đang trôi qua rất nhanh...");
        }

        public void ShowToast(string message, float duration = 3.5f)
        {
            if (_toastCoroutine != null) StopCoroutine(_toastCoroutine);
            _toastCoroutine = StartCoroutine(ToastRoutine(message, duration));
        }

        private IEnumerator ToastRoutine(string message, float duration)
        {
            if (toastPanelObj != null) toastPanelObj.SetActive(true);
            if (toastText != null) toastText.text = message;

            yield return new WaitForSeconds(duration);

            if (toastPanelObj != null) toastPanelObj.SetActive(false);
            _toastCoroutine = null;
        }
    }
}
