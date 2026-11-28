using DeadlineRush.Core;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Cửa chuyển vùng giữa 6 khu vực (tốn 0 phút, gọi AreaManager.TransitionTo).
    /// Hỗ trợ đi bộ xuyên qua (triggerOnEnter) hoặc nhấn phím E để chuyển vùng (M4).
    /// </summary>
    public class AreaTransition : Interactable
    {
        [Header("Transition Target")]
        [SerializeField] private AreaId targetArea = AreaId.Hallway;
        [SerializeField] private Transform destinationSpawn;
        [SerializeField] private bool triggerOnEnter = true;

        public AreaId TargetArea => targetArea;

        public override bool CanInteract(RunState state)
        {
            if (triggerOnEnter)
            {
                return false;
            }

            if (targetArea == AreaId.SecretArea && state != null && !state.secretAreaOpened)
            {
                return false;
            }

            return true;
        }

        public override void Interact()
        {
            PerformTransition();
        }

        protected override void OnTriggerEnter2D(Collider2D other)
        {
            base.OnTriggerEnter2D(other);

            if (!triggerOnEnter)
            {
                return;
            }

            PlayerController player = ResolvePlayer(other);
            if (player == null || player.IsMovementLocked)
            {
                return;
            }

            if (AreaManager.Instance != null && AreaManager.Instance.IsOnTransitionCooldown)
            {
                return;
            }

            PerformTransition();
        }

        public void Configure(AreaId target, Transform spawn, bool onEnter = true)
        {
            targetArea = target;
            destinationSpawn = spawn;
            triggerOnEnter = onEnter;
        }

        private void PerformTransition()
        {
            if (AreaManager.Instance == null)
            {
                return;
            }

            AreaManager.Instance.TransitionTo(targetArea, destinationSpawn);
        }
    }
}
