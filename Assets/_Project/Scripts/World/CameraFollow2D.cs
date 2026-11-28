using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Camera 2D orthographic bám theo Player và kẹp trong giới hạn Bounds của khu vực hiện tại.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothSpeed = 10f;
        [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

        private Bounds _bounds;
        private bool _hasBounds;
        private Camera _cam;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                if (PlayerController.Instance != null)
                {
                    target = PlayerController.Instance.transform;
                }
                else
                {
                    return;
                }
            }

            Vector3 desired = ComputeClampedPosition(target.position + offset);
            transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * smoothSpeed);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        public void SetBounds(Bounds areaBounds)
        {
            _bounds = areaBounds;
            _hasBounds = areaBounds.size.x > 0.1f && areaBounds.size.y > 0.1f;
        }

        public void SnapToTarget()
        {
            if (target == null && PlayerController.Instance != null)
            {
                target = PlayerController.Instance.transform;
            }

            if (target != null)
            {
                transform.position = ComputeClampedPosition(target.position + offset);
            }
        }

        private Vector3 ComputeClampedPosition(Vector3 desired)
        {
            if (!_hasBounds || _cam == null || !_cam.orthographic)
            {
                return desired;
            }

            float halfHeight = _cam.orthographicSize;
            float halfWidth = halfHeight * _cam.aspect;

            float minX = _bounds.min.x + halfWidth;
            float maxX = _bounds.max.x - halfWidth;
            float minY = _bounds.min.y + halfHeight;
            float maxY = _bounds.max.y - halfHeight;

            float x = minX <= maxX ? Mathf.Clamp(desired.x, minX, maxX) : _bounds.center.x;
            float y = minY <= maxY ? Mathf.Clamp(desired.y, minY, maxY) : _bounds.center.y;

            return new Vector3(x, y, offset.z);
        }
    }
}
