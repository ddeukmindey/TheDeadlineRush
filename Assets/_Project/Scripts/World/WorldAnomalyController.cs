using System.Collections;
using DeadlineRush.Core;
using DeadlineRush.Systems;
using DeadlineRush.UI;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Điều phối phản hồi hình ảnh/vật thể trong thế giới game cho các sự kiện E01–E09 (M8).
    /// Lắng nghe EventBus, không tự ý sửa trực tiếp các biến chỉ số trong RunState.
    /// </summary>
    public class WorldAnomalyController : MonoBehaviour
    {
        public static WorldAnomalyController Instance { get; private set; }

        [Header("E01 - Dorm Anomaly")]
        [SerializeField] private Transform dormAnomalyProp;
        [SerializeField] private Vector3 dormAnomalyShiftOffset = new Vector3(1.1f, 0.45f, 0f);
        [SerializeField] private float dormAnomalyShiftRotationZ = 18f;
        [SerializeField] private GameObject e01InspectPoint;

        [Header("E02 - Dorm Phone")]
        [SerializeField] private GameObject phoneAlertIndicator;

        [Header("E04 / E05 - Hallway Anomalies")]
        [SerializeField] private Transform hallwayDoorTransform;
        [SerializeField] private GameObject hallwayShadowFigure;
        [SerializeField] private Vector3 shadowBaseLocalOffset = Vector3.zero;

        [Header("E06 / E07 - Computer Anomalies")]
        [SerializeField] private SpriteRenderer dormComputerGlow;
        [SerializeField] private SpriteRenderer labComputerGlow;

        [Header("E08 - Library Hint")]
        [SerializeField] private GameObject libraryPasscodeSparkle;

        private Vector3 _dormPropOriginalPos;
        private Quaternion _dormPropOriginalRot;
        private bool _hasSavedDormPropOrigin;
        private Coroutine _doorShakeRoutine;
        private Coroutine _shadowRoutine;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            CacheOriginalTransforms();
            ResetAnomalyVisuals();
        }

        private void OnEnable()
        {
            EventBus.OnGameEventTriggered += HandleGameEventTriggered;
            EventBus.OnAreaChanged += HandleAreaChanged;
            EventBus.OnAttemptOpened += HandleAttemptOpened;
        }

        private void OnDisable()
        {
            EventBus.OnGameEventTriggered -= HandleGameEventTriggered;
            EventBus.OnAreaChanged -= HandleAreaChanged;
            EventBus.OnAttemptOpened -= HandleAttemptOpened;
        }

        public void ConfigureReferences(
            Transform dormProp,
            GameObject e01Inspect,
            GameObject phoneAlert,
            Transform hallwayDoor,
            GameObject shadowFigure,
            SpriteRenderer dormGlow,
            SpriteRenderer labGlow,
            GameObject librarySparkle)
        {
            dormAnomalyProp = dormProp;
            e01InspectPoint = e01Inspect;
            phoneAlertIndicator = phoneAlert;
            hallwayDoorTransform = hallwayDoor;
            hallwayShadowFigure = shadowFigure;
            dormComputerGlow = dormGlow;
            labComputerGlow = labGlow;
            libraryPasscodeSparkle = librarySparkle;

            CacheOriginalTransforms();
            ResetAnomalyVisuals();
        }

        private void CacheOriginalTransforms()
        {
            if (dormAnomalyProp != null)
            {
                _dormPropOriginalPos = dormAnomalyProp.localPosition;
                _dormPropOriginalRot = dormAnomalyProp.localRotation;
                _hasSavedDormPropOrigin = true;
            }

            if (hallwayShadowFigure != null)
            {
                shadowBaseLocalOffset = hallwayShadowFigure.transform.localPosition;
            }
        }

        private void HandleAreaChanged(AreaId area)
        {
            RunState run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            if (run != null && run.minute == 0 && run.firedEvents.Count == 0)
            {
                ResetAnomalyVisuals();
            }
        }

        private void HandleAttemptOpened(int attemptNumber)
        {
            RunState run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            if (run == null)
            {
                return;
            }

            if (attemptNumber == GameConfig.Attempt27
                || run.progress >= GameConfig.Attempt27ProgressMin
                || run.minute >= GameConfig.Attempt27MinuteMin)
            {
                ClueSystem.AddClue(run, ClueSystem.ClueAttemptData);
            }
        }

        private void HandleGameEventTriggered(string eventId)
        {
            switch (eventId)
            {
                case "E01":
                    TriggerE01DormAnomaly();
                    break;
                case "E02":
                    if (phoneAlertIndicator != null) phoneAlertIndicator.SetActive(true);
                    break;
                case "E04":
                    TriggerE04DoorKnock();
                    break;
                case "E05":
                    TriggerE05HallwayShadow();
                    break;
                case "E06":
                    TriggerE06ComputerGlitch();
                    break;
                case "E07":
                    TriggerE07ProjectCompleted();
                    break;
                case "E08":
                    if (libraryPasscodeSparkle != null) libraryPasscodeSparkle.SetActive(true);
                    break;
                case "E09":
                    if (libraryPasscodeSparkle != null) libraryPasscodeSparkle.SetActive(false);
                    break;
            }
        }

        private void TriggerE01DormAnomaly()
        {
            if (dormAnomalyProp != null)
            {
                if (!_hasSavedDormPropOrigin)
                {
                    CacheOriginalTransforms();
                }

                dormAnomalyProp.localPosition = _dormPropOriginalPos + dormAnomalyShiftOffset;
                dormAnomalyProp.localRotation = Quaternion.Euler(0f, 0f, dormAnomalyShiftRotationZ);
            }

            if (e01InspectPoint != null)
            {
                e01InspectPoint.SetActive(true);
            }
        }

        private void TriggerE04DoorKnock()
        {
            if (hallwayDoorTransform == null)
            {
                return;
            }

            if (_doorShakeRoutine != null)
            {
                StopCoroutine(_doorShakeRoutine);
            }

            _doorShakeRoutine = StartCoroutine(DoorShakeRoutine(hallwayDoorTransform));
        }

        private void TriggerE05HallwayShadow()
        {
            if (hallwayShadowFigure == null)
            {
                return;
            }

            RunState run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            SpriteRenderer sr = hallwayShadowFigure.GetComponent<SpriteRenderer>();

            // Biến thể bóng người theo lựa chọn flag từ tin nhắn E02
            Vector3 offset = Vector3.zero;
            Color shadowTint = new Color(0.1f, 0.1f, 0.14f, 0.85f);

            if (run != null)
            {
                if (run.flags.Contains(PhoneUI.FlagInvestigate))
                {
                    offset = new Vector3(-0.8f, 0f, 0f);
                    shadowTint = new Color(0.25f, 0.08f, 0.12f, 0.92f);
                }
                else if (run.flags.Contains(PhoneUI.FlagReply))
                {
                    offset = new Vector3(0.4f, 0.25f, 0f);
                    shadowTint = new Color(0.12f, 0.12f, 0.22f, 0.88f);
                }
            }

            hallwayShadowFigure.transform.localPosition = shadowBaseLocalOffset + offset;
            if (sr != null)
            {
                sr.color = shadowTint;
            }

            if (_shadowRoutine != null)
            {
                StopCoroutine(_shadowRoutine);
            }

            _shadowRoutine = StartCoroutine(ShowShadowTemporarilyRoutine());
        }

        private void TriggerE06ComputerGlitch()
        {
            Color glitchColor = new Color(0.3f, 0.95f, 0.85f, 0.55f);
            SetGlow(dormComputerGlow, true, glitchColor);
            SetGlow(labComputerGlow, true, glitchColor);

            RunState run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;
            if (run != null)
            {
                ClueSystem.AddClue(run, ClueSystem.ClueAttemptData);
            }
        }

        private void TriggerE07ProjectCompleted()
        {
            Color completedRed = new Color(0.95f, 0.2f, 0.2f, 0.7f);
            SetGlow(dormComputerGlow, true, completedRed);
            SetGlow(labComputerGlow, true, completedRed);

            if (GameManager.Instance != null && GameManager.Instance.Memory != null)
            {
                GameManager.Instance.Memory.AddUnlockedAttempt(GameConfig.Attempt28);
            }
        }

        private void ResetAnomalyVisuals()
        {
            if (_doorShakeRoutine != null)
            {
                StopCoroutine(_doorShakeRoutine);
                _doorShakeRoutine = null;
            }

            if (_shadowRoutine != null)
            {
                StopCoroutine(_shadowRoutine);
                _shadowRoutine = null;
            }

            if (dormAnomalyProp != null && _hasSavedDormPropOrigin)
            {
                dormAnomalyProp.localPosition = _dormPropOriginalPos;
                dormAnomalyProp.localRotation = _dormPropOriginalRot;
            }

            if (e01InspectPoint != null) e01InspectPoint.SetActive(false);
            if (phoneAlertIndicator != null) phoneAlertIndicator.SetActive(false);
            if (hallwayShadowFigure != null) hallwayShadowFigure.SetActive(false);
            if (libraryPasscodeSparkle != null) libraryPasscodeSparkle.SetActive(false);

            SetGlow(dormComputerGlow, false, Color.clear);
            SetGlow(labComputerGlow, false, Color.clear);
        }

        private static void SetGlow(SpriteRenderer sr, bool active, Color color)
        {
            if (sr == null)
            {
                return;
            }

            sr.enabled = active;
            sr.color = color;
        }

        private static IEnumerator DoorShakeRoutine(Transform doorTf)
        {
            Vector3 origin = doorTf.localPosition;
            float elapsed = 0f;
            const float duration = 0.6f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float shake = Mathf.Sin(elapsed * 55f) * 0.06f * (1f - elapsed / duration);
                doorTf.localPosition = origin + new Vector3(shake, 0f, 0f);
                yield return null;
            }

            doorTf.localPosition = origin;
        }

        private IEnumerator ShowShadowTemporarilyRoutine()
        {
            hallwayShadowFigure.SetActive(true);
            yield return new WaitForSeconds(4.5f);
            hallwayShadowFigure.SetActive(false);
            _shadowRoutine = null;
        }
    }
}
