using TravisRFrench.ActionPlatformerRoguelite.Application;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.StartingWeapon
{
    /// <summary>
    /// Exclusive full-screen starting-weapon picker under <see cref="UIRoot"/> Screens layer.
    /// Opened from the Hub interactable; pauses while visible. Does not spend meta currency.
    /// </summary>
    public sealed class StartingWeaponScreen : UIScreen
    {
        [SerializeField]
        private StartingWeaponView view;
        [SerializeField]
        private MetaProgressionService metaProgression;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private RunMetaBootstrap runMetaBootstrap;

        private StartingWeaponPresenter presenter;
        private InputActionAsset runtimeActions;
        private InputAction cancelAction;

        private void Awake()
        {
            this.ResolveDependencies();
            if (this.view == null)
            {
                this.view = this.GetComponent<StartingWeaponView>();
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
            this.presenter?.PushEquipped();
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
            if (this.view == null || this.metaProgression == null)
            {
                return;
            }

            this.presenter = new StartingWeaponPresenter(
                this.view,
                this.metaProgression,
                onCloseRequested: this.RequestClose,
                onEquipped: _ => this.EquipSavedWeapon());
            this.presenter.Initialize();
        }

        private void EquipSavedWeapon()
        {
            if (this.runMetaBootstrap == null)
            {
                this.runMetaBootstrap = Object.FindAnyObjectByType<RunMetaBootstrap>();
            }

            this.runMetaBootstrap?.ApplyEquippedStartingWeapon();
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
            this.runtimeActions.name = this.actions.name + " (StartingWeapon Cancel)";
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
