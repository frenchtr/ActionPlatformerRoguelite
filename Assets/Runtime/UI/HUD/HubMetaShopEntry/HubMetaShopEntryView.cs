using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HubMetaShopEntry
{
    public sealed class HubMetaShopEntryView : MonoBehaviour, IHubMetaShopEntryView
    {
        [SerializeField]
        private GameObject root;
        [SerializeField]
        private Button openShopButton;
        [SerializeField]
        private TextMeshProUGUI currencyLabel;

        public event Action OpenShopClicked;

        private void Awake()
        {
            if (this.root == null)
            {
                this.root = this.gameObject;
            }
        }

        private void OnEnable()
        {
            if (this.openShopButton != null)
            {
                this.openShopButton.onClick.AddListener(this.OnOpenClicked);
            }
        }

        private void OnDisable()
        {
            if (this.openShopButton != null)
            {
                this.openShopButton.onClick.RemoveListener(this.OnOpenClicked);
            }
        }

        public void SetVisible(bool visible)
        {
            if (this.root != null)
            {
                this.root.SetActive(visible);
            }
        }

        public void SetBalance(int balance)
        {
            if (this.currencyLabel != null)
            {
                this.currencyLabel.text = $"Currency: {balance}";
            }
        }

        private void OnOpenClicked()
        {
            this.OpenShopClicked?.Invoke();
        }
    }
}
