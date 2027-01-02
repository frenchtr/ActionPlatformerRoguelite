using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings.PendingOfferingBadge
{
    /// <summary>
    /// Opens the deferred level-up offering queue from Player/Select and shows that binding
    /// on the badge. The label follows the device the player is actually using.
    /// </summary>
    public sealed class PendingOfferingSelectInput : MonoBehaviour
    {
        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private GameplayInputGate inputGate;

        [SerializeField]
        private PendingOfferingBadgeView badgeView;

        private InputActionAsset runtimeActions;
        private InputAction selectAction;
        private string activeGroup;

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
            this.RefreshBindingPromptForActiveDevice();

            if (this.selectAction == null || !this.selectAction.WasPressedThisFrame())
            {
                return;
            }

            if (this.uiService == null || !this.uiService.IsBound)
            {
                return;
            }

            if (ActiveBoonsInspectSession.IsOpen)
            {
                if (this.uiService.PendingLevelUpOfferingCount <= 0)
                {
                    return;
                }

                ActiveBoonsInspectSession.TryClose();
                this.uiService.TryOpenPendingLevelUpOffering();
                return;
            }

            if (this.inputGate != null && this.inputGate.IsLocked)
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
            }
            else
            {
                this.selectAction.Enable();
            }

            this.activeGroup = InputBindingPrompt.DefaultGroup(Gamepad.current, Keyboard.current, Mouse.current);
            this.PublishBindingPrompt();
        }

        private void RefreshBindingPromptForActiveDevice()
        {
            var next = InputBindingPrompt.NextGroup(
                this.activeGroup,
                Gamepad.current,
                Keyboard.current,
                Mouse.current);
            if (next == this.activeGroup)
            {
                return;
            }

            this.activeGroup = next;
            this.PublishBindingPrompt();
        }

        private void PublishBindingPrompt()
        {
            if (this.badgeView == null)
            {
                this.badgeView = this.GetComponent<PendingOfferingBadgeView>();
            }

            var displayAction = this.actions != null
                ? this.actions.FindAction("Player/Select", throwIfNotFound: false)
                : this.selectAction;
            this.badgeView?.SetBindingPrompt(InputBindingPrompt.Format(displayAction, this.activeGroup));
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
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(this.runtimeActions);
                }
                else
                {
                    DestroyImmediate(this.runtimeActions);
                }

                this.runtimeActions = null;
            }
        }
    }
}
