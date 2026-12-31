using TMPro;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub
{
    public sealed class HubCurrencyView : MonoBehaviour, IHubCurrencyView
    {
        [SerializeField]
        private TextMeshProUGUI currencyLabel;

        public void SetCurrencyText(string text)
        {
            if (this.currencyLabel == null)
            {
                return;
            }

            this.currencyLabel.text = text ?? string.Empty;
        }
    }
}
