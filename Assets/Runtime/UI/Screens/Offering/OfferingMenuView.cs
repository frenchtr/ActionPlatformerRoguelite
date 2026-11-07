using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering
{
    public class OfferingMenuView : MonoBehaviour, IOfferingMenuView
    {
        [SerializeField]
        private GameObject root;
        [SerializeField]
        private OfferingCardView[] cards = Array.Empty<OfferingCardView>();

        public event Action<int> OfferingChosen;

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

                card.Button.onClick.AddListener(() => this.OfferingChosen?.Invoke(index));
            }

            if (this.root == null)
            {
                this.root = this.gameObject;
            }
        }

        public void Show(IReadOnlyList<OfferingPresentation> offerings)
        {
            if (offerings == null)
            {
                throw new ArgumentNullException(nameof(offerings));
            }

            for (var i = 0; i < this.cards.Length; i++)
            {
                var card = this.cards[i];
                if (card == null)
                {
                    continue;
                }

                var hasOffering = i < offerings.Count;
                if (card.Button != null)
                {
                    card.Button.gameObject.SetActive(hasOffering);
                }

                if (!hasOffering)
                {
                    card.SetInteractable(false);
                    continue;
                }

                card.Bind(offerings[i]);
                card.SetInteractable(true);
            }

            this.root.SetActive(true);
        }

        public void Hide()
        {
            if (this.root != null)
            {
                this.root.SetActive(false);
            }

            for (var i = 0; i < this.cards.Length; i++)
            {
                this.cards[i]?.SetInteractable(false);
            }
        }
    }
}
