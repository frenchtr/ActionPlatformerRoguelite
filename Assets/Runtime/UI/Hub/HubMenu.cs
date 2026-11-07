using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub
{
    public sealed class HubMenu : MonoBehaviour
    {
        [SerializeField]
        private Button startRunButton;
        [SerializeField]
        private MetaCurrencyWallet wallet;
        [SerializeField]
        private TMPro.TextMeshProUGUI currencyLabel;

        private void OnEnable()
        {
            Time.timeScale = 1f;
            if (this.startRunButton != null)
            {
                this.startRunButton.onClick.AddListener(this.OnStartRun);
            }

            this.RefreshCurrency();
        }

        private void OnDisable()
        {
            if (this.startRunButton != null)
            {
                this.startRunButton.onClick.RemoveListener(this.OnStartRun);
            }
        }

        private void OnStartRun()
        {
            SceneFlow.LoadRun();
        }

        private void RefreshCurrency()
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
