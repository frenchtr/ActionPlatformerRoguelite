using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Application;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.SignatureAbility
{
    /// <summary>
    /// Exclusive Hub screen that lists signature abilities and equips one.
    /// Opened from the Hub counter; pauses while visible.
    /// </summary>
    public sealed class SignatureAbilityScreen : UIScreen
    {
        [SerializeField]
        private SignatureAbilityView view;

        [SerializeField]
        private MetaProgressionService metaProgression;

        [SerializeField]
        private SignatureAbilityCatalog catalog;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private InputActionAsset actions;

        private SignatureAbilityPresenter presenter;
        private InputActionAsset runtimeActions;
        private InputAction cancelAction;

        private void Awake()
        {
            this.ResolveDependencies();
            if (this.view == null)
            {
                this.view = this.GetComponent<SignatureAbilityView>();
            }

            this.EnsurePresenter();
        }

        private void OnDestroy()
        {
            this.UnbindCancel();
            this.presenter?.Dispose();
        }

        private void LateUpdate()
        {
            if (!this.IsVisible || this.cancelAction == null)
            {
                return;
            }

            if (this.cancelAction.WasPressedThisFrame())
            {
                this.RequestClose();
            }
        }

        protected override void OnShown()
        {
            this.ResolveDependencies();
            this.EnsurePresenter();
            this.view?.Show();
            this.presenter?.Refresh();
            this.BindCancel();
        }

        protected override void OnHidden()
        {
            this.UnbindCancel();
            this.view?.Hide();
        }

        private void EnsurePresenter()
        {
            if (this.presenter != null)
            {
                return;
            }

            this.ResolveDependencies();
            if (this.view == null || this.metaProgression == null || this.catalog == null)
            {
                return;
            }

            this.presenter = new SignatureAbilityPresenter(
                this.view,
                this.metaProgression,
                this.catalog,
                onEquipped: this.EquipOnCaster,
                onCloseRequested: this.RequestClose);
            this.presenter.Initialize();
        }

        private void EquipOnCaster(string abilityId)
        {
            var root = this.playerService?.Player?.Root;
            if (root == null)
            {
                return;
            }

            var caster = root.GetComponent<AbilityCasterModule>()
                ?? root.GetComponentInChildren<AbilityCasterModule>(true);
            SignatureAbilityEquipper.Equip(caster, this.catalog, abilityId);
        }

        private void RequestClose()
        {
            if (this.uiService != null
                && this.uiService.IsBound
                && this.uiService.ActiveScreen == this)
            {
                this.uiService.Hide();
                return;
            }

            this.view?.Hide();
            this.gameObject.SetActive(false);
        }

        private void ResolveDependencies()
        {
            if (ApplicationManager.Instance?.Service == null)
            {
                return;
            }

            var service = ApplicationManager.Instance.Service;
            if (this.metaProgression == null)
            {
                this.metaProgression = service.MetaProgression as MetaProgressionService;
            }
        }

        private void BindCancel()
        {
            this.UnbindCancel();

            if (this.actions == null)
            {
                return;
            }

            this.runtimeActions = Instantiate(this.actions);
            this.runtimeActions.name = this.actions.name + " (Signature Ability Cancel)";
            var map = this.runtimeActions.FindActionMap("UI", throwIfNotFound: false);
            this.cancelAction = map?.FindAction("Cancel", throwIfNotFound: false);
            this.cancelAction?.Enable();
        }

        private void UnbindCancel()
        {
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
