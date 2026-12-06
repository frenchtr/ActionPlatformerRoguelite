using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Shop
{
    public sealed class ShopMenuView : MonoBehaviour, IShopMenuView
    {
        [SerializeField]
        private GameObject root;

        [SerializeField]
        private ShopCardView[] cards = Array.Empty<ShopCardView>();

        [SerializeField]
        private TMP_Text goldLabel;

        [SerializeField]
        private Button leaveButton;

        public event Action<int> ItemChosen;

        public event Action LeaveChosen;

        public bool IsVisible => this.root != null && this.root.activeSelf;

        private void Awake()
        {
            for (var i = 0; i < this.cards.Length; i++)
            {
                var index = i;
                var card = this.cards[i];
                if (card?.Button == null)
                {
                    continue;
                }

                card.Button.onClick.AddListener(() => this.ItemChosen?.Invoke(index));
            }

            if (this.leaveButton != null)
            {
                this.leaveButton.onClick.AddListener(() => this.LeaveChosen?.Invoke());
            }

            if (this.root == null || this.root == this.gameObject)
            {
                // Prefer a child panel so Hide never deactivates the UIScreen host mid-Show.
                this.root = this.ResolveContentRoot();
            }
        }

        public void Show(IReadOnlyList<ShopPresentation> stock, int goldBalance)
        {
            this.Apply(stock, goldBalance);
            if (this.root != null)
            {
                this.root.SetActive(true);
            }
        }

        public void Refresh(IReadOnlyList<ShopPresentation> stock, int goldBalance)
        {
            this.Apply(stock, goldBalance);
        }

        public void Hide()
        {
            // Never deactivate this GameObject — it hosts ShopScreen / UIScreen.
            if (this.root != null && this.root != this.gameObject)
            {
                this.root.SetActive(false);
            }

            for (var i = 0; i < this.cards.Length; i++)
            {
                this.cards[i]?.SetInteractable(false);
            }
        }

        private GameObject ResolveContentRoot()
        {
            var panel = this.transform.Find("Panel");
            return panel != null ? panel.gameObject : this.gameObject;
        }

        private void Apply(IReadOnlyList<ShopPresentation> stock, int goldBalance)
        {
            if (stock == null)
            {
                throw new ArgumentNullException(nameof(stock));
            }

            if (this.goldLabel != null)
            {
                this.goldLabel.text = $"Gold: {goldBalance}";
            }

            for (var i = 0; i < this.cards.Length; i++)
            {
                var card = this.cards[i];
                if (card == null)
                {
                    continue;
                }

                var hasItem = i < stock.Count;
                if (card.Button != null)
                {
                    card.Button.gameObject.SetActive(hasItem);
                }

                if (!hasItem)
                {
                    card.SetInteractable(false);
                    continue;
                }

                var presentation = stock[i];
                card.Bind(presentation);
                card.SetInteractable(!presentation.IsSold && presentation.CanAfford);
            }
        }
    }
}
