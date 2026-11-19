using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub
{
    /// <summary>
    /// Hub-only HUD that shows the persistent meta-currency balance.
    /// Start-run is owned by the Hub exit Gate via <c>RunController</c> when present.
    /// </summary>
    public sealed class HubCurrencyHud : MonoBehaviour
    {
        [SerializeField]
        private MetaCurrencyWallet wallet;
        [SerializeField]
        private TMPro.TextMeshProUGUI currencyLabel;

        private void OnEnable()
        {
            if (this.wallet != null)
            {
                this.wallet.BalanceChanged += this.Refresh;
            }

            this.Refresh();
        }

        private void OnDisable()
        {
            if (this.wallet != null)
            {
                this.wallet.BalanceChanged -= this.Refresh;
            }
        }

        public void Refresh()
        {
            if (this.currencyLabel == null)
            {
                return;
            }

            var balance = this.wallet != null ? this.wallet.Balance : 0;
            this.currencyLabel.text = $"Currency: {balance}";
        }
    }
}
