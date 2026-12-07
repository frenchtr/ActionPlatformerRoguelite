using System;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop
{
    /// <summary>
    /// View bindings for one meta-shop upgrade row prefab instance.
    /// </summary>
    public sealed class MetaShopRowView : MonoBehaviour
    {
        [SerializeField]
        private TextMeshProUGUI titleText;
        [SerializeField]
        private TextMeshProUGUI descriptionText;
        [SerializeField]
        private TextMeshProUGUI costText;
        [SerializeField]
        private TextMeshProUGUI statusText;
        [SerializeField]
        private TextMeshProUGUI buyLabel;
        [SerializeField]
        private Button buyButton;
        [SerializeField]
        private MetaShopChoiceChrome chrome;

        public event Action PurchaseClicked;

        private void OnEnable()
        {
            if (this.buyButton != null)
            {
                this.buyButton.onClick.AddListener(this.OnBuyClicked);
            }
        }

        private void OnDisable()
        {
            if (this.buyButton != null)
            {
                this.buyButton.onClick.RemoveListener(this.OnBuyClicked);
            }
        }

        public void Bind(MetaShopRowPresentation presentation)
        {
            this.gameObject.SetActive(true);

            if (this.titleText != null)
            {
                this.titleText.text = presentation.Title ?? string.Empty;
            }

            if (this.descriptionText != null)
            {
                this.descriptionText.text = presentation.Description ?? string.Empty;
                this.descriptionText.color = DialogChromePalette.InkDim;
            }

            if (this.costText != null)
            {
                this.costText.text = presentation.IsOwned
                    ? "Owned"
                    : $"Cost: {presentation.Cost}";
                this.costText.color = DialogChromePalette.Ember;
            }

            if (this.statusText != null)
            {
                if (presentation.IsOwned)
                {
                    this.statusText.text = "Owned";
                    this.statusText.color = DialogChromePalette.Ember;
                }
                else if (presentation.CanAfford)
                {
                    this.statusText.text = "Available";
                    this.statusText.color = DialogChromePalette.Ink;
                }
                else
                {
                    this.statusText.text = "Need more currency";
                    this.statusText.color = DialogChromePalette.InkDim;
                }
            }

            if (this.buyLabel != null)
            {
                this.buyLabel.text = presentation.IsOwned ? "Owned" : "Buy";
            }

            if (this.buyButton != null)
            {
                this.buyButton.interactable = !presentation.IsOwned && presentation.CanAfford;
            }

            if (this.titleText != null)
            {
                this.titleText.color = presentation.CanAfford || presentation.IsOwned
                    ? DialogChromePalette.Ink
                    : DialogChromePalette.InkDim;
            }

            this.chrome?.Refresh();
        }

        private void OnBuyClicked()
        {
            this.PurchaseClicked?.Invoke();
        }
    }
}
