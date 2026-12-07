using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Pause
{
    /// <summary>
    /// Reads the Pause action from its own input-asset clone so the gameplay input gate
    /// cannot swallow the key that closes the menu.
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
            if (this.pauseAction == null || !this.pauseAction.WasPressedThisFrame())
            {
                return;
            }

            if (this.uiService == null || !this.uiService.IsBound || this.pauseScreen == null)
            {
                return;
            }

            if (this.pauseScreen.IsReturningHome)
            {
                return;
            }

            var active = this.uiService.ActiveScreen;
            var result = PauseMenuPolicy.Toggle(
                pauseIsActive: active == this.pauseScreen,
                otherExclusiveScreen: active != null && active != this.pauseScreen,
                anyOverlay: this.uiService.OverlayCount > 0);

            switch (result)
            {
                case PauseToggleResult.Shown:
                    this.uiService.Show(this.pauseScreen);
                    break;
                case PauseToggleResult.Hidden:
                    this.uiService.Hide();
                    break;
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
        }

        private void UnbindActions()
        {
            if (this.pauseAction != null)
            {
                this.pauseAction.Disable();
                this.pauseAction = null;
            }

            if (this.runtimeActions != null)
            {
                Destroy(this.runtimeActions);
                this.runtimeActions = null;
            }
        }
    }
}
