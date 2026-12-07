using System;
using System.Collections.Generic;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop
{
    public sealed class MetaShopView : MonoBehaviour, IMetaShopView
    {
        [SerializeField]
        private GameObject root;
        [SerializeField]
        private TextMeshProUGUI balanceLabel;
        [SerializeField]
        private Button closeButton;
        [SerializeField]
        private MetaShopRowView rowPrefab;
        [SerializeField]
        private Transform rowsParent;

        private readonly List<MetaShopRowView> rows = new();
        private readonly List<string> rowIds = new();
        private readonly List<Button> buyButtons = new();

        public event Action<string> PurchaseClicked;

        public event Action CloseClicked;

        private void Awake()
        {
            if (this.root == null)
            {
                this.root = this.gameObject;
            }
        }

        private void OnEnable()
        {
            if (this.closeButton != null)
            {
                this.closeButton.onClick.AddListener(this.OnCloseClicked);
            }
        }

        private void OnDisable()
        {
            if (this.closeButton != null)
            {
                this.closeButton.onClick.RemoveListener(this.OnCloseClicked);
            }
        }

        private void OnDestroy()
        {
            this.ClearRows();
        }

        public void Show()
        {
            if (this.root != null)
            {
                this.root.SetActive(true);
            }
        }

        public void Hide()
        {
            if (this.root != null)
            {
                this.root.SetActive(false);
            }
        }

        public void SetBalance(int balance)
        {
            if (this.balanceLabel != null)
            {
                this.balanceLabel.text = $"Currency: {balance}";
            }
        }

        public void SetRows(IReadOnlyList<MetaShopRowPresentation> presentations)
        {
            var count = presentations?.Count ?? 0;
            this.EnsureRowCount(count);
            this.rowIds.Clear();
            this.buyButtons.Clear();

            for (var i = 0; i < this.rows.Count; i++)
            {
                var row = this.rows[i];
                if (row == null)
                {
                    continue;
                }

                if (i >= count)
                {
                    row.gameObject.SetActive(false);
                    this.rowIds.Add(null);
                    continue;
                }

                var presentation = presentations[i];
                this.rowIds.Add(presentation.Id);
                row.Bind(presentation);

                var buy = row.BuyButton;
                if (buy != null && buy.interactable && buy.gameObject.activeInHierarchy)
                {
                    this.buyButtons.Add(buy);
                }
            }

            this.WireNavigation();
            Canvas.ForceUpdateCanvases();
            this.FocusDefault();
        }

        private void WireNavigation()
        {
            if (this.buyButtons.Count == 0)
            {
                if (this.closeButton != null)
                {
                    this.closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
                }

                return;
            }

            for (var i = 0; i < this.buyButtons.Count; i++)
            {
                var button = this.buyButtons[i];
                var navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = i > 0 ? this.buyButtons[i - 1] : this.closeButton,
                    selectOnDown = i < this.buyButtons.Count - 1 ? this.buyButtons[i + 1] : null,
                };
                button.navigation = navigation;
            }

            if (this.closeButton != null)
            {
                this.closeButton.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnDown = this.buyButtons[0],
                };
            }
        }

        private void FocusDefault()
        {
            if (this.buyButtons.Count > 0)
            {
                var eventSystem = EventSystem.current;
                if (eventSystem != null)
                {
                    eventSystem.SetSelectedGameObject(this.buyButtons[0].gameObject);
                }

                return;
            }

            if (this.closeButton != null)
            {
                var eventSystem = EventSystem.current;
                eventSystem?.SetSelectedGameObject(this.closeButton.gameObject);
            }
        }

        private void EnsureRowCount(int count)
        {
            if (this.rowPrefab == null || this.rowsParent == null)
            {
                return;
            }

            while (this.rows.Count < count)
            {
                var instance = Instantiate(this.rowPrefab, this.rowsParent);
                instance.name = $"Row{this.rows.Count}";
                var index = this.rows.Count;
                instance.PurchaseClicked += () => this.OnBuyClicked(index);
                this.rows.Add(instance);
            }
        }

        private void ClearRows()
        {
            for (var i = 0; i < this.rows.Count; i++)
            {
                var row = this.rows[i];
                if (row == null)
                {
                    continue;
                }

                Destroy(row.gameObject);
            }

            this.rows.Clear();
            this.rowIds.Clear();
            this.buyButtons.Clear();
        }

        private void OnBuyClicked(int index)
        {
            if (index < 0 || index >= this.rowIds.Count)
            {
                return;
            }

            var id = this.rowIds[index];
            if (!string.IsNullOrEmpty(id))
            {
                this.PurchaseClicked?.Invoke(id);
            }
        }

        private void OnCloseClicked()
        {
            this.CloseClicked?.Invoke();
        }
    }
}
