using System;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Style;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.StartingWeapon
{
    /// <summary>
    /// View bindings for one starting-weapon row prefab instance.
    /// </summary>
    public sealed class StartingWeaponRowView : MonoBehaviour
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

        public void Bind(StartingWeaponRowPresentation presentation)
        {
            this.gameObject.SetActive(true);

            if (this.titleText != null)
            {
                this.titleText.text = presentation.Title ?? string.Empty;
                this.titleText.fontSize = UiTypeScale.CardTitle;
                this.titleText.color = DialogChromePalette.Ink;
            }

            if (this.descriptionText != null)
            {
                this.descriptionText.text = presentation.Description ?? string.Empty;
                this.descriptionText.fontSize = UiTypeScale.Body;
                this.descriptionText.color = DialogChromePalette.InkDim;
            }

            if (this.costText != null)
            {
                this.costText.text = string.Empty;
                this.costText.gameObject.SetActive(false);
            }

            if (this.statusText != null)
            {
                this.statusText.fontSize = UiTypeScale.Caption;
                this.statusText.text = presentation.IsEquipped ? "Equipped" : string.Empty;
                this.statusText.color = DialogChromePalette.Ember;
            }

            if (this.buyLabel != null)
            {
                this.buyLabel.text = presentation.IsEquipped ? "Equipped" : "Equip";
                this.buyLabel.fontSize = UiTypeScale.CompactButton;
                this.buyLabel.textWrappingMode = TextWrappingModes.NoWrap;
            }

            if (this.buyButton != null)
            {
                this.buyButton.interactable = true;
            }

            this.chrome?.Refresh();
        }

        private void OnEquipClicked()
        {
            this.EquipClicked?.Invoke();
        }
    }
}
