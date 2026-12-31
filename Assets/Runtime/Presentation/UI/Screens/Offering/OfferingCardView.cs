using System;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Offering
{
    [Serializable]
    public sealed class OfferingCardView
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
        private Image frameImage;
        [SerializeField]
        private TMP_Text rarityText;
        [SerializeField]
        private Button rerollButton;

        public Button Button => this.button;

        public Button RerollButton => this.rerollButton;

        public void Bind(OfferingPresentation presentation)
        {
            if (this.titleText != null)
            {
                this.titleText.text = presentation.Title ?? string.Empty;
            }

            if (this.descriptionText != null)
            {
                this.descriptionText.text = presentation.Description ?? string.Empty;
            }

            if (this.iconImage != null)
            {
                this.iconImage.sprite = presentation.Icon;
                this.iconImage.enabled = presentation.Icon != null;
            }

            this.EnsureChrome();
            if (this.frameImage != null)
            {
                this.frameImage.enabled = presentation.ShowRarity;
                if (presentation.ShowRarity)
                {
                    this.frameImage.color = BoonRarityColors.For(presentation.Rarity);
                }
            }

            if (this.rarityText != null)
            {
                this.rarityText.gameObject.SetActive(presentation.ShowRarity);
                this.rarityText.text = presentation.ShowRarity
                    ? BoonRarityColors.Label(presentation.Rarity, presentation.Rank, presentation.RankCap)
                    : string.Empty;
                if (presentation.ShowRarity)
                {
                    this.rarityText.color = BoonRarityColors.For(presentation.Rarity);
                }
            }
        }

        private void EnsureChrome()
        {
            if (this.button == null)
            {
                return;
            }

            if (this.frameImage == null)
            {
                var frameObject = new GameObject("RarityBar", typeof(RectTransform));
                var frameRect = (RectTransform)frameObject.transform;
                frameRect.SetParent(this.button.transform, false);
                frameRect.anchorMin = new Vector2(0f, 1f);
                frameRect.anchorMax = new Vector2(1f, 1f);
                frameRect.pivot = new Vector2(0.5f, 1f);
                frameRect.sizeDelta = new Vector2(0f, 8f);
                frameRect.anchoredPosition = Vector2.zero;
                this.frameImage = frameObject.AddComponent<Image>();
                this.frameImage.raycastTarget = false;
            }

            if (this.rarityText == null)
            {
                var labelObject = new GameObject("Rarity", typeof(RectTransform));
                var labelRect = (RectTransform)labelObject.transform;
                labelRect.SetParent(this.button.transform, false);
                labelRect.anchorMin = new Vector2(0f, 1f);
                labelRect.anchorMax = new Vector2(1f, 1f);
                labelRect.pivot = new Vector2(0.5f, 1f);
                labelRect.sizeDelta = new Vector2(-16f, 22f);
                labelRect.anchoredPosition = new Vector2(0f, -10f);
                this.rarityText = labelObject.AddComponent<TextMeshProUGUI>();
                var font = this.titleText != null ? this.titleText.font : TMP_Settings.defaultFontAsset;
                this.rarityText.font = font;
                this.rarityText.fontSize = 16f;
                this.rarityText.alignment = TextAlignmentOptions.Center;
                this.rarityText.raycastTarget = false;
                if (font != null)
                {
                    this.rarityText.fontSharedMaterial = font.material;
                }
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (this.button != null)
            {
                this.button.interactable = interactable;
            }
        }

        public void SetRerollAvailable(bool available, bool interactable)
        {
            if (this.rerollButton == null)
            {
                return;
            }

            // The plate is a hint for the reroll binding. The card button confirms.
            _ = interactable;
            this.rerollButton.onClick.RemoveAllListeners();
            this.rerollButton.navigation = new Navigation { mode = Navigation.Mode.None };
            this.rerollButton.interactable = false;
            this.rerollButton.enabled = false;
            if (this.rerollButton.targetGraphic != null)
            {
                this.rerollButton.targetGraphic.raycastTarget = false;
            }

            this.rerollButton.gameObject.SetActive(available);
        }
    }
}
