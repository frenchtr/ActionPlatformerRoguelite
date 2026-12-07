using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.PendingOfferingBadge
{
    /// <summary>
    /// Temporary gamepad Select / Tab hotkey to open the deferred level-up offering queue.
    /// </summary>
    public sealed class PendingOfferingSelectInput : MonoBehaviour
    {
        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private GameplayInputGate inputGate;

        private InputActionAsset runtimeActions;
        private InputAction selectAction;

        private void OnEnable()
        {
            this.BindActions();
        }

        private void OnDisable()
        {
            this.UnbindActions();
        }

        private void OnDestroy()
        {
            this.UnbindActions();
        }

        private void Update()
        {
            if (this.selectAction == null || !this.selectAction.WasPressedThisFrame())
            {
                return;
            }

            if (this.inputGate != null && this.inputGate.IsLocked)
            {
                return;
            }

            if (this.uiService == null || !this.uiService.IsBound)
            {
                return;
            }

            if (this.uiService.PendingLevelUpOfferingCount <= 0)
            {
                return;
            }

            this.uiService.TryOpenPendingLevelUpOffering();
        }

        private void BindActions()
        {
            this.UnbindActions();

            if (this.actions == null)
            {
                return;
            }

            this.runtimeActions = Instantiate(this.actions);
            this.runtimeActions.name = this.actions.name + " (PendingOffering Select)";

            var map = this.runtimeActions.FindActionMap("Player", throwIfNotFound: false);
            this.selectAction = map?.FindAction("Select", throwIfNotFound: false);
            if (this.selectAction == null)
            {
                Debug.LogWarning(
                    "[PendingOfferingSelectInput] Missing Player/Select action; level-up hotkey disabled.",
                    this);
                this.UnbindActions();
                return;
            }

            this.selectAction.Enable();
        }

        private void UnbindActions()
        {
            if (this.selectAction != null)
            {
                this.selectAction.Disable();
                this.selectAction = null;
            }

            if (this.runtimeActions != null)
            {
                Destroy(this.runtimeActions);
                this.runtimeActions = null;
            }
        }
    }
}
