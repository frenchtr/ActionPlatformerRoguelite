using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Runs.Pause
{
    /// <summary>
    /// Reads Pause and UI/Cancel from its own input-asset clone so the gameplay input gate
    /// cannot swallow the key that opens or resumes the menu.
    /// </summary>
    public sealed class PauseInput : MonoBehaviour
    {
        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private PauseScreen pauseScreen;

        private InputActionAsset runtimeActions;
        private InputAction pauseAction;
        private InputAction cancelAction;
        private int shownOnFrame = -1;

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
            if (this.uiService == null || !this.uiService.IsBound || this.pauseScreen == null)
            {
                return;
            }

            if (this.pauseScreen.IsReturningHome)
            {
                return;
            }

            if (this.pauseAction != null && this.pauseAction.WasPressedThisFrame())
            {
                var active = this.uiService.ActiveScreen;
                var result = PauseMenuPolicy.Toggle(
                    pauseIsActive: active == this.pauseScreen,
                    otherExclusiveScreen: active != null && active != this.pauseScreen,
                    anyOverlay: this.uiService.OverlayCount > 0 || ActiveBoonsInspectSession.IsOpen);

                switch (result)
                {
                    case PauseToggleResult.Shown:
                        this.uiService.Show(this.pauseScreen);
                        this.shownOnFrame = Time.frameCount;
                        break;
                    case PauseToggleResult.Hidden:
                        this.uiService.Hide();
                        break;
                }

                return;
            }

            if (this.cancelAction == null || !this.cancelAction.WasPressedThisFrame())
            {
                return;
            }

            var pauseIsActive = this.uiService.ActiveScreen == this.pauseScreen;
            var openedThisFrame = Time.frameCount == this.shownOnFrame;
            var settingsOpen = this.pauseScreen.IsSettingsOpen;

            if (PauseMenuPolicy.CloseSettingsOnCancel(pauseIsActive, settingsOpen, openedThisFrame))
            {
                this.pauseScreen.CloseSettings();
                return;
            }

            if (PauseMenuPolicy.ResumeOnCancel(
                    pauseIsActive,
                    returningHome: this.pauseScreen.IsReturningHome,
                    openedThisFrame,
                    settingsOpen))
            {
                this.uiService.Hide();
            }
        }

        private void BindActions()
        {
            this.UnbindActions();

            if (this.actions == null)
            {
                Debug.LogWarning("[PauseInput] Input actions are not assigned.", this);
                return;
            }

            this.runtimeActions = Instantiate(this.actions);
            this.runtimeActions.name = this.actions.name + " (Pause Runtime)";

            var map = this.runtimeActions.FindActionMap("Player", throwIfNotFound: false);
            this.pauseAction = map != null ? map.FindAction("Pause", throwIfNotFound: false) : null;
            if (this.pauseAction == null)
            {
                Debug.LogError("[PauseInput] Missing Pause action on the Player map.", this);
                this.UnbindActions();
                return;
            }

            this.pauseAction.Enable();

            var uiMap = this.runtimeActions.FindActionMap("UI", throwIfNotFound: false);
            this.cancelAction = uiMap != null ? uiMap.FindAction("Cancel", throwIfNotFound: false) : null;
            if (this.cancelAction == null)
            {
                Debug.LogWarning("[PauseInput] Missing Cancel action on the UI map.", this);
            }
            else
            {
                this.cancelAction.Enable();
            }
        }

        private void UnbindActions()
        {
            if (this.pauseAction != null)
            {
                this.pauseAction.Disable();
                this.pauseAction = null;
            }

            if (this.cancelAction != null)
            {
                this.cancelAction.Disable();
                this.cancelAction = null;
            }

            if (this.runtimeActions != null)
            {
                Destroy(this.runtimeActions);
                this.runtimeActions = null;
            }
        }
    }
}
