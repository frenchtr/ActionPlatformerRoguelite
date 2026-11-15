using System;
using TMPro;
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
        private Button buyButton;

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
            }

            if (this.costText != null)
            {
                this.costText.text = presentation.IsOwned
                    ? "Owned"
                    : $"Cost: {presentation.Cost}";
            }

            if (this.statusText != null)
            {
                if (presentation.IsOwned)
                {
                    this.statusText.text = "Owned";
                }
                else if (presentation.CanAfford)
                {
                    this.statusText.text = "Available";
                }
                else
                {
                    this.statusText.text = "Need more currency";
                }
            }

            if (this.buyButton != null)
            {
                this.buyButton.interactable = !presentation.IsOwned && presentation.CanAfford;
            }
        }

        private void OnBuyClicked()
        {
            this.PurchaseClicked?.Invoke();
        }
    }
}
