using DeadlineRush.Core;
using DeadlineRush.Systems;
using UnityEngine;

namespace DeadlineRush.World
{
    /// <summary>
    /// Đối tượng tương tác thực thi một ActionDefinition qua ActionSystem (ví dụ: Giường ngủ act_rest) (M4).
    /// </summary>
    public class ActionInteractable : Interactable
    {
        [Header("Action Config")]
        [SerializeField] private string fallbackActionId = "act_rest";
        [SerializeField] private ActionDefinition actionDefinition;
        [SerializeField] private string optionalDialogueGroupOnFail;

        public override bool CanInteract(RunState state)
        {
            if (EventBus.IsDialogueOpen)
            {
                return false;
            }

            ActionDefinition def = ResolveAction();
            if (def == null)
            {
                return false;
            }

            if (ActionSystem.Instance != null)
            {
                return ActionSystem.Instance.CanPerform(def);
            }

            return state == null || !def.requiresArea || state.currentArea == def.requiredArea;
        }

        public override void Interact()
        {
            if (EventBus.IsDialogueOpen)
            {
                return;
            }

            ActionDefinition def = ResolveAction();
            if (def == null)
            {
                return;
            }

            if (ActionSystem.Instance != null)
            {
                if (!ActionSystem.Instance.CanPerform(def) && !string.IsNullOrEmpty(optionalDialogueGroupOnFail))
                {
                    EventBus.RaiseDialogueRequested(optionalDialogueGroupOnFail, false);
                    return;
                }

                ActionSystem.Instance.RequestPerform(def);
            }
            else
            {
                Debug.LogWarning($"[ActionInteractable] ActionSystem.Instance is null for '{def.actionId}'.");
            }
        }

        public void Configure(string actionId, ActionDefinition asset = null)
        {
            fallbackActionId = actionId;
            actionDefinition = asset;
        }

        protected ActionDefinition ResolveAction()
        {
            if (actionDefinition != null)
            {
                return actionDefinition;
            }

            return WorldDefinitionCatalog.GetOrCreateAction(fallbackActionId);
        }
    }
}
