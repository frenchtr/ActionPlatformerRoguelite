using System;
using System.Collections.Generic;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Hub.MetaShop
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

            MenuListNavigation.WireVertical(this.buyButtons, this.closeButton);
            Canvas.ForceUpdateCanvases();
            MenuListNavigation.Focus(null, this.buyButtons, this.closeButton);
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
