using System;
using System.Collections.Generic;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.CardTooltips;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops.ShopMenu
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

        [SerializeField]
        private InputActionAsset actions;

        private InputActionAsset runtimeActions;
        private InputAction cancelAction;
        private ShopPresentation[] shown = Array.Empty<ShopPresentation>();
        private CardTooltipPanel tooltipPanel;
        private CardSelectionTooltips selectionTooltips;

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

        private void OnDestroy()
        {
            this.UnbindCancel();
        }

        private void LateUpdate()
        {
            // After PauseInput.Update, so Escape still counts as an open overlay.
            if (!this.IsVisible)
            {
                return;
            }

            if (this.cancelAction != null && this.cancelAction.WasPressedThisFrame())
            {
                if (this.selectionTooltips != null && this.selectionTooltips.TryHandleCancel())
                {
                    return;
                }

                this.LeaveChosen?.Invoke();
                return;
            }

            this.selectionTooltips?.Refresh();
        }

        public void Show(IReadOnlyList<ShopPresentation> stock, int goldBalance)
        {
            this.Apply(stock, goldBalance);
            if (this.root != null)
            {
                this.root.SetActive(true);
            }

            this.BindCancel();
            UIScreenFocus.SelectFirst(this);
        }

        public void Refresh(IReadOnlyList<ShopPresentation> stock, int goldBalance)
        {
            this.Apply(stock, goldBalance);
        }

        public void Hide()
        {
            this.tooltipPanel?.Hide();
            this.UnbindCancel();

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

            this.shown = new ShopPresentation[stock.Count];
            for (var i = 0; i < stock.Count; i++)
            {
                this.shown[i] = stock[i];
            }

            this.EnsureTooltips();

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
                // Keep unsold cards in the nav graph even when unaffordable; presenter rejects buys.
                // Sold cards drop out so focus must be repaired after Refresh.
                card.SetInteractable(!presentation.IsSold);
            }

            this.WireControllerNavigation(stock.Count);
            UIScreenFocus.EnsureValid(this);
        }

        private void WireControllerNavigation(int stockCount)
        {
            var activeCount = Mathf.Min(this.cards.Length, stockCount);
            Button firstBuyable = null;
            Button previousBuyable = null;

            for (var i = 0; i < activeCount; i++)
            {
                var button = this.cards[i]?.Button;
                if (button == null || !button.gameObject.activeInHierarchy || !button.interactable)
                {
                    continue;
                }

                if (firstBuyable == null)
                {
                    firstBuyable = button;
                }

                if (previousBuyable != null)
                {
                    var prevNav = previousBuyable.navigation;
                    prevNav.mode = Navigation.Mode.Explicit;
                    prevNav.selectOnRight = button;
                    previousBuyable.navigation = prevNav;

                    button.navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit,
                        selectOnLeft = previousBuyable,
                        selectOnDown = this.leaveButton,
                    };
                }
                else
                {
                    button.navigation = new Navigation
                    {
                        mode = Navigation.Mode.Explicit,
                        selectOnDown = this.leaveButton,
                    };
                }

                previousBuyable = button;
            }

            if (this.leaveButton != null)
            {
                this.leaveButton.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = previousBuyable != null ? previousBuyable : firstBuyable,
                };
            }
        }

        private void BindCancel()
        {
            this.UnbindCancel();

            if (this.actions == null)
            {
                return;
            }

            this.runtimeActions = Instantiate(this.actions);
            this.runtimeActions.name = this.actions.name + " (Shop Cancel)";
            var map = this.runtimeActions.FindActionMap("UI", throwIfNotFound: false);
            this.cancelAction = map?.FindAction("Cancel", throwIfNotFound: false);
            this.cancelAction?.Enable();
        }

        private void EnsureTooltips()
        {
            var parent = this.root != null ? this.root.transform : this.transform;
            this.tooltipPanel = CardTooltipPanel.Ensure(parent);
            this.selectionTooltips = this.GetComponent<CardSelectionTooltips>()
                ?? this.gameObject.AddComponent<CardSelectionTooltips>();
            this.selectionTooltips.Bind(
                this.tooltipPanel,
                this.FindFocusedCardIndex,
                this.DescribeTooltip);
        }

        private int FindFocusedCardIndex()
        {
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            var selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            if (selected == null)
            {
                return -1;
            }

            for (var i = 0; i < this.cards.Length; i++)
            {
                if (this.cards[i]?.Button != null && selected == this.cards[i].Button.gameObject)
                {
                    return i;
                }
            }

            return -1;
        }

        private string DescribeTooltip(int index)
        {
            if (index < 0 || index >= this.shown.Length)
            {
                return string.Empty;
            }

            var presentation = this.shown[index];
            return string.IsNullOrEmpty(presentation.Tooltip)
                ? presentation.Title + "\n" + presentation.Description
                : presentation.Tooltip;
        }

        private void UnbindCancel()
        {
            if (this.cancelAction != null)
            {
                this.cancelAction.Disable();
                this.cancelAction = null;
            }

            if (this.runtimeActions != null)
            {
                Destroy(this.runtimeActions);
                this.runtimeActions = null;
            }
        }
    }
}
