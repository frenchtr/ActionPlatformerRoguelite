using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Runs.RunCurrency
{
    /// <summary>
    /// HUD readout for gold and meta currency. Stays visible in the Hub and during a run.
    /// </summary>
    public sealed class RunCurrencyHud : MonoBehaviour
    {
        [SerializeField]
        private RunCurrencyView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private MetaCurrencyWallet metaWallet;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private GoldWalletBehaviour goldWallet;

        private RunCurrencyPresenter presenter;

        private void Start()
        {
            if (this.view == null)
            {
                this.view = this.GetComponent<RunCurrencyView>();
            }

            if (this.view == null)
            {
                Debug.LogError("[RunCurrencyHud] RunCurrencyView is not assigned.", this);
                return;
            }

            if (this.signalBus == null)
            {
                Debug.LogWarning(
                    "[RunCurrencyHud] ScriptableSignalBus is not assigned. Gold will not rebind when a run starts.",
                    this);
            }

            this.presenter = new RunCurrencyPresenter(
                this.view,
                this.signalBus,
                this.metaWallet,
                this.ResolveGold);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        private IGoldBalanceSource ResolveGold()
        {
            if (this.goldWallet != null)
            {
                return this.goldWallet;
            }

            return RunGoldAccess.Balance;
        }
    }
}
