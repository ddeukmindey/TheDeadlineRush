using System;
using System.Collections.Generic;
using DeadlineRush.Core;
using DeadlineRush.Systems;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Quản lý 6 khu vực (Dorm, Hallway, Library, Lab, Canteen, SecretArea) trên cùng 1 Scene (M4).
    /// Chuyển vùng tốn 0 phút, dịch chuyển Player và phát EventBus.RaiseAreaChanged.
    /// </summary>
    public class AreaManager : MonoBehaviour
    {
        public static AreaManager Instance { get; private set; }

        [Serializable]
        public class AreaZone
        {
            public AreaId areaId;
            public string displayName;
            public Transform spawnPoint;
            public Bounds cameraBounds = new Bounds(Vector3.zero, new Vector3(18f, 12f, 10f));
        }

        [Header("Areas")]
        [SerializeField] private List<AreaZone> areaZones = new List<AreaZone>();
        [SerializeField] private float transitionCooldownSeconds = 0.35f;

        private float _lastTransitionTime = -10f;
        private bool _isTransitioningInternally;
        private AreaId _activeArea = AreaId.Dorm;

        /// <summary>Khu vực hiện tại đang hiển thị.</summary>
        public AreaId ActiveArea => _activeArea;

        /// <summary>Có đang trong cooldown chống nhảy ngược cổng chuyển vùng không.</summary>
        public bool IsOnTransitionCooldown => Time.unscaledTime - _lastTransitionTime < transitionCooldownSeconds;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnEnable()
        {
            EventBus.OnAreaChanged += HandleExternalAreaChanged;
        }

        private void OnDisable()
        {
            EventBus.OnAreaChanged -= HandleExternalAreaChanged;
        }

        /// <summary>
        /// Thiết lập danh sách vùng khu vực (dùng bởi Editor builder hoặc khởi tạo runtime).
        /// </summary>
        public void SetAreaZones(List<AreaZone> zones)
        {
            areaZones = zones ?? new List<AreaZone>();
        }

        /// <summary>
        /// Tìm cấu hình AreaZone theo AreaId.
        /// </summary>
        public AreaZone GetZone(AreaId areaId)
        {
            for (int i = 0; i < areaZones.Count; i++)
            {
                if (areaZones[i].areaId == areaId)
                {
                    return areaZones[i];
                }
            }

            return null;
        }

        /// <summary>
        /// Chuyển người chơi sang khu vực đích. Tốn 0 phút game.
        /// </summary>
        public bool TransitionTo(AreaId targetArea, Transform customSpawnPoint = null)
        {
            RunState run = GameManager.Instance != null ? GameManager.Instance.CurrentRun : null;

            // Bảo vệ lớp 2: SecretArea chỉ vào được sau khi mở khóa mật mã 2728
            if (targetArea == AreaId.SecretArea && run != null && !run.secretAreaOpened)
            {
                Debug.LogWarning("[AreaManager] Blocked transition to SecretArea: door is still locked.");
                return false;
            }

            Transform spawn = customSpawnPoint != null ? customSpawnPoint : GetZone(targetArea)?.spawnPoint;
            MovePlayerTo(spawn);

            _lastTransitionTime = Time.unscaledTime;
            _activeArea = targetArea;

            if (run != null)
            {
                run.currentArea = targetArea;
            }

            ApplyCameraBounds(targetArea);

            _isTransitioningInternally = true;
            EventBus.RaiseAreaChanged(targetArea);
            _isTransitioningInternally = false;

            // Đánh giá các sự kiện gắn điều kiện InArea (E01, E04, E05, E06...) ngay khi vừa bước vào phòng
            if (run != null)
            {
                EventDirector director = FindAnyObjectByType<EventDirector>();
                if (director != null)
                {
                    director.Evaluate(run);
                }
            }

            Debug.Log($"[AreaManager] Transitioned to {targetArea} (0 minutes cost).");
            return true;
        }

        private void HandleExternalAreaChanged(AreaId area)
        {
            if (_isTransitioningInternally)
            {
                return;
            }

            // Khi StartNewRun() phát OnAreaChanged(Dorm), đưa Player về lại spawn của khu vực đó
            _activeArea = area;
            MovePlayerTo(GetZone(area)?.spawnPoint);
            ApplyCameraBounds(area);

            if (area == AreaId.Dorm && PlayerController.Instance != null)
            {
                PlayerController.Instance.ResetForNewRun();
            }
        }

        private static void MovePlayerTo(Transform targetTransform)
        {
            if (targetTransform == null || PlayerController.Instance == null)
            {
                return;
            }

            Transform playerTf = PlayerController.Instance.transform;
            Vector3 dest = targetTransform.position;
            dest.z = playerTf.position.z;
            playerTf.position = dest;

            Rigidbody2D rb = PlayerController.Instance.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.position = new Vector2(dest.x, dest.y);
            }
        }

        private void ApplyCameraBounds(AreaId area)
        {
            AreaZone zone = GetZone(area);
            if (zone == null)
            {
                return;
            }

            CameraFollow2D camFollow = Camera.main != null ? Camera.main.GetComponent<CameraFollow2D>() : null;
            if (camFollow != null)
            {
                camFollow.SetBounds(zone.cameraBounds);
                camFollow.SnapToTarget();
            }
        }
    }
}
