using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu
{
    [Serializable]
    public sealed class ShopCardView
    {
        [SerializeField]
        private Button button;

        [SerializeField]
        private Image iconImage;

        [SerializeField]
        private TMP_Text titleText;

        [SerializeField]
        private TMP_Text descriptionText;

        [SerializeField]
        private TMP_Text priceText;

        public Button Button => this.button;

        public void Bind(ShopPresentation presentation)
        {
            if (this.titleText != null)
            {
                this.titleText.text = presentation.Title ?? string.Empty;
            }

            if (this.descriptionText != null)
            {
                this.descriptionText.richText = true;
                this.descriptionText.text = presentation.Description ?? string.Empty;
            }

            if (this.iconImage != null)
            {
                this.iconImage.sprite = presentation.Icon;
                this.iconImage.enabled = presentation.Icon != null;
            }

            if (this.priceText != null)
            {
                this.priceText.text = presentation.IsSold
                    ? "Sold"
                    : $"{presentation.Price}g";
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (this.button != null)
            {
                this.button.interactable = interactable;
            }
        }
    }
}
