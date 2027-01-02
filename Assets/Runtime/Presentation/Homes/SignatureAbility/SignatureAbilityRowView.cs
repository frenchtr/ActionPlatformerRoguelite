using System;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Homes.SignatureAbility
{
    /// <summary>
    /// View bindings for one signature-ability row. Field names match the meta-shop row prefab.
    /// </summary>
    public sealed class SignatureAbilityRowView : MonoBehaviour
    {
        [SerializeField]
        private Image iconImage;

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

        public event Action EquipClicked;

        public Button EquipButton => this.buyButton;

        private void OnEnable()
        {
            if (this.buyButton != null)
            {
                this.buyButton.onClick.AddListener(this.OnEquipClicked);
            }
        }

        private void OnDisable()
        {
            if (this.buyButton != null)
            {
                this.buyButton.onClick.RemoveListener(this.OnEquipClicked);
            }
        }

        public void Bind(SignatureAbilityRowPresentation presentation)
        {
            this.gameObject.SetActive(true);

            if (this.iconImage != null)
            {
                this.iconImage.sprite = presentation.Icon;
                this.iconImage.enabled = presentation.Icon != null;
                this.iconImage.preserveAspect = true;
                this.iconImage.color = Color.white;
            }

            if (this.titleText != null)
            {
                this.titleText.text = presentation.Title ?? string.Empty;
                this.titleText.fontSize = UiTypeScale.CardTitle;
                this.titleText.color = DialogChromePalette.Ink;
            }

            if (this.descriptionText != null)
            {
                this.descriptionText.richText = true;
                this.descriptionText.text = presentation.Description ?? string.Empty;
                this.descriptionText.fontSize = UiTypeScale.Body;
                this.descriptionText.color = DialogChromePalette.InkDim;
            }

            HideMetaColumn();

            if (this.buyLabel != null)
            {
                this.buyLabel.text = presentation.IsEquipped ? "Equipped" : "Equip";
                this.buyLabel.fontSize = UiTypeScale.CompactButton;
                this.buyLabel.textWrappingMode = TextWrappingModes.NoWrap;
            }

            if (this.buyButton != null)
            {
                // Stay selectable after equip so the highlight remains on this row.
                this.buyButton.interactable = true;
            }

            this.chrome?.Refresh();
        }

        private void HideMetaColumn()
        {
            var column = this.statusText != null
                ? this.statusText.transform.parent
                : this.costText != null ? this.costText.transform.parent : null;
            if (column != null && column != this.transform)
            {
                column.gameObject.SetActive(false);
                return;
            }

            if (this.costText != null)
            {
                this.costText.text = string.Empty;
                this.costText.gameObject.SetActive(false);
            }

            if (this.statusText != null)
            {
                this.statusText.text = string.Empty;
                this.statusText.gameObject.SetActive(false);
            }
        }

        private void OnEquipClicked()
        {
            this.EquipClicked?.Invoke();
        }
    }
}
