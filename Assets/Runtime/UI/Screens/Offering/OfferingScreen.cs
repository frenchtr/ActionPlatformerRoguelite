using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering
{
    public sealed class OfferingScreen : UIScreen
    {
        [SerializeField]
        private OfferingHostBehaviour recipientHost;
        [SerializeField]
        private OfferingMenuView view;
        [SerializeField]
        private ScriptableSignalBus signalBus;
        [SerializeField]
        private CompositeOfferingPool pool;
        [SerializeField]
        private CompositeOfferingPool bossRewardPool;
        [SerializeField]
        private CompositeOfferingPool eliteRewardPool;
        [SerializeField]
        private UIService uiService;

        [SerializeField]
        private ScriptablePlayerService playerService;
        [SerializeField]
        private OfferingRerollPolicy rerollPolicy;

        private OfferingMenuPresenter presenter;
        private bool useBossRewardPool;
        private bool useEliteRewardPool;

        public CompositeOfferingPool BossRewardPool => this.bossRewardPool;

        public CompositeOfferingPool EliteRewardPool => this.eliteRewardPool;

        public bool IsShowingChoices => this.presenter != null && this.presenter.IsOpen;

        public string DescribeOpenChoices() =>
            this.presenter != null ? this.presenter.DescribeChoices() : "Offering presenter not ready.";

        public bool TryPickChoice(int index) =>
            this.presenter != null && this.presenter.TryPick(index);

        public int OpenChoiceCount => this.presenter != null ? this.presenter.ChoiceCountOpen : 0;

        public void CloseOpenChoices() => this.presenter?.CloseChoices();

        private void Awake()
        {
            // Defer presenter creation until OnShown so the player host is bound.
            this.view?.Hide();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        public void PrepareBossReward()
        {
            this.useBossRewardPool = true;
            this.useEliteRewardPool = false;
        }

        public void PrepareEliteReward()
        {
            this.useEliteRewardPool = true;
            this.useBossRewardPool = false;
        }

        protected override void OnShown()
        {
            this.EnsurePresenter();
            if (this.presenter == null)
            {
                Debug.LogWarning(
                    $"OfferingScreen: cannot open choices ({this.DescribeMissingDependencies()}).",
                    this);
                this.useBossRewardPool = false;
                this.useEliteRewardPool = false;
                this.RequestClose();
                return;
            }

            CompositeOfferingPool overridePool = null;
            var allowBack = !this.useEliteRewardPool && !this.useBossRewardPool;
            if (this.useEliteRewardPool)
            {
                overridePool = this.eliteRewardPool;
            }
            else if (this.useBossRewardPool)
            {
                overridePool = this.bossRewardPool;
            }

            this.useBossRewardPool = false;
            this.useEliteRewardPool = false;
            this.presenter.OpenChoices(overridePool, allowBack);
        }

        private void EnsurePresenter()
        {
            var host = this.ResolveHost();
            if (this.pool == null || this.view == null || this.signalBus == null || host == null)
            {
                return;
            }

            // Rebuild each show so a late-bound player host is never stuck as null
            // from an earlier Awake/show attempt.
            if (this.presenter != null)
            {
                this.presenter.Dispose();
                this.presenter = null;
            }

            this.presenter = new OfferingMenuPresenter(
                this.view,
                this.signalBus,
                this.pool,
                host,
                onCloseRequested: this.RequestClose,
                rerollsPerOffering: this.ResolveRerollsPerOffering(),
                onBackRequested: this.RequestBack);
            this.presenter.Initialize();
        }

        private string DescribeMissingDependencies()
        {
            var missing = new System.Collections.Generic.List<string>();
            if (this.view == null)
            {
                missing.Add("view");
            }

            if (this.pool == null)
            {
                missing.Add("pool");
            }

            if (this.signalBus == null)
            {
                missing.Add("signalBus");
            }

            if (this.ResolveHost() == null)
            {
                missing.Add("offering host (recipientHost / playerService)");
            }

            return missing.Count > 0 ? "missing " + string.Join(", ", missing) : "unknown";
        }

        private int ResolveRerollsPerOffering()
        {
            var additional = 0;
            var meta = ApplicationManager.Instance?.Service?.MetaProgression;
            if (meta != null)
            {
                additional = meta.GetAdditionalOfferingRerollsPerOffering();
            }

            if (this.rerollPolicy == null)
            {
                return additional < 0 ? 0 : additional;
            }

            return this.rerollPolicy.Resolve(additional);
        }

        private IOfferingHost ResolveHost()
        {
            if (this.recipientHost != null)
            {
                return this.recipientHost;
            }

            this.recipientHost = this.playerService?.Player?.OfferingHost;
            if (this.recipientHost != null)
            {
                return this.recipientHost;
            }

            this.recipientHost = Object.FindFirstObjectByType<OfferingHostBehaviour>();
            return this.recipientHost;
        }

        protected override void OnHidden()
        {
            this.useBossRewardPool = false;
            this.useEliteRewardPool = false;
            this.presenter?.CloseChoices();
        }

        private void RequestClose()
        {
            if (this.uiService == null || !this.uiService.IsBound)
            {
                return;
            }

            this.uiService.PopOverlay(this);
            this.uiService.NotifyOfferingClosed();
        }

        private void RequestBack()
        {
            if (this.uiService == null || !this.uiService.IsBound)
            {
                return;
            }

            this.uiService.PopOverlay(this);
            this.uiService.NotifyOfferingDismissed();
        }
    }
}
