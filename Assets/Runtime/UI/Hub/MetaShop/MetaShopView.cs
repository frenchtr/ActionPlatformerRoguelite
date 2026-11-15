using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop
{
    public sealed class MetaShopView : MonoBehaviour, IMetaShopView
    {
        [Serializable]
        private sealed class RowBindings
        {
            public TextMeshProUGUI titleText;
            public TextMeshProUGUI descriptionText;
            public TextMeshProUGUI costText;
            public Button buyButton;
            public TextMeshProUGUI statusText;
        }

        [SerializeField]
        private GameObject root;
        [SerializeField]
        private TextMeshProUGUI balanceLabel;
        [SerializeField]
        private Button closeButton;
        [SerializeField]
        private RowBindings[] rows = Array.Empty<RowBindings>();

        private string[] rowIds = Array.Empty<string>();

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
            this.BindButtons(true);
            if (this.closeButton != null)
            {
                this.closeButton.onClick.AddListener(this.OnCloseClicked);
            }
        }

        private void OnDisable()
        {
            this.BindButtons(false);
            if (this.closeButton != null)
            {
                this.closeButton.onClick.RemoveListener(this.OnCloseClicked);
            }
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
            if (this.rows == null)
            {
                return;
            }

            this.rowIds = new string[this.rows.Length];
            for (var i = 0; i < this.rows.Length; i++)
            {
                var binding = this.rows[i];
                if (binding == null)
                {
                    continue;
                }

                if (presentations == null || i >= presentations.Count)
                {
                    SetRowVisible(binding, false);
                    this.rowIds[i] = null;
                    continue;
                }

                var presentation = presentations[i];
                this.rowIds[i] = presentation.Id;
                SetRowVisible(binding, true);

                if (binding.titleText != null)
                {
                    binding.titleText.text = presentation.Title ?? string.Empty;
                }

                if (binding.descriptionText != null)
                {
                    binding.descriptionText.text = presentation.Description ?? string.Empty;
                }

                if (binding.costText != null)
                {
                    binding.costText.text = presentation.IsOwned
                        ? "Owned"
                        : $"Cost: {presentation.Cost}";
                }

                if (binding.statusText != null)
                {
                    if (presentation.IsOwned)
                    {
                        binding.statusText.text = "Owned";
                    }
                    else if (presentation.CanAfford)
                    {
                        binding.statusText.text = "Available";
                    }
                    else
                    {
                        binding.statusText.text = "Need more currency";
                    }
                }

                if (binding.buyButton != null)
                {
                    binding.buyButton.interactable = !presentation.IsOwned && presentation.CanAfford;
                }
            }
        }

        private void BindButtons(bool bind)
        {
            if (this.rows == null)
            {
                return;
            }

            for (var i = 0; i < this.rows.Length; i++)
            {
                var binding = this.rows[i];
                if (binding?.buyButton == null)
                {
                    continue;
                }

                var index = i;
                binding.buyButton.onClick.RemoveAllListeners();
                if (bind)
                {
                    binding.buyButton.onClick.AddListener(() => this.OnBuyClicked(index));
                }
            }
        }

        private void OnBuyClicked(int index)
        {
            if (this.rowIds == null || index < 0 || index >= this.rowIds.Length)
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

        private static void SetRowVisible(RowBindings binding, bool visible)
        {
            if (binding.buyButton != null)
            {
                binding.buyButton.gameObject.SetActive(visible);
            }
            else if (binding.titleText != null)
            {
                binding.titleText.gameObject.SetActive(visible);
            }
        }
    }
}
