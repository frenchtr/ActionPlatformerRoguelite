using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RunCurrency
{
    /// <summary>
    /// In-run HUD readout for gold and meta currency. Hidden in the Hub, shown once a run begins.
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

        [SerializeField]
        private RunController runController;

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
                    "[RunCurrencyHud] ScriptableSignalBus is not assigned. The readout will not follow run start and hub return.",
                    this);
            }

            var inRun = this.runController != null && this.runController.RunActive;
            this.presenter = new RunCurrencyPresenter(
                this.view,
                this.signalBus,
                this.metaWallet,
                this.ResolveGold);
            this.presenter.Initialize(inRun);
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

            return this.playerService?.Player?.GoldWallet;
        }
    }
}
