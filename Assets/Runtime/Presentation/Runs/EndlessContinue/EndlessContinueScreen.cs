using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Runs.EndlessContinue
{
    public sealed class EndlessContinueScreen : UIScreen
    {
        [SerializeField]
        private EndlessContinueView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private UIService uiService;

        private EndlessContinuePresenter presenter;

        private void Awake()
        {
            if (this.view == null)
            {
                Debug.LogError("[EndlessContinue] View is not assigned.", this);
                return;
            }

            this.presenter = new EndlessContinuePresenter(this.view, this.OnContinue, this.OnReturnToHub);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        protected override void OnShown()
        {
            this.presenter?.Show();
        }

        protected override void OnHidden()
        {
            this.view?.Hide();
        }

        private void OnContinue()
        {
            this.PublishChoice(continueRun: true);
        }

        private void OnReturnToHub()
        {
            this.PublishChoice(continueRun: false);
        }

        private void PublishChoice(bool continueRun)
        {
            ISignalBus bus = this.signalBus;
            bus?.Publish(new EndlessContinueChoiceSignal(continueRun));
            this.Dismiss();
        }

        private void Dismiss()
        {
            if (this.uiService != null && this.uiService.IsBound)
            {
                this.uiService.PopOverlay(this);
                return;
            }

            this.view?.Hide();
            this.gameObject.SetActive(false);
        }
    }
}
