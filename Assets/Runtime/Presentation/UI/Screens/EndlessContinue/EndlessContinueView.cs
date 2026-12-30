using System;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EndlessContinue
{
    public sealed class EndlessContinueView : MonoBehaviour, IEndlessContinueView
    {
        [SerializeField]
        private GameObject root;

        [SerializeField]
        private Button continueButton;

        [SerializeField]
        private Button returnToHubButton;

        public event Action ContinueClicked;

        public event Action ReturnToHubClicked;

        private void Awake()
        {
            if (this.root == null)
            {
                this.root = this.gameObject;
            }
        }

        private void OnEnable()
        {
            if (this.continueButton != null)
            {
                this.continueButton.onClick.AddListener(this.OnContinueClicked);
            }

            if (this.returnToHubButton != null)
            {
                this.returnToHubButton.onClick.AddListener(this.OnReturnToHubClicked);
            }
        }

        private void OnDisable()
        {
            if (this.continueButton != null)
            {
                this.continueButton.onClick.RemoveListener(this.OnContinueClicked);
            }

            if (this.returnToHubButton != null)
            {
                this.returnToHubButton.onClick.RemoveListener(this.OnReturnToHubClicked);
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
            if (this.root != null && this.root != this.gameObject)
            {
                this.root.SetActive(false);
            }
        }

        private void OnContinueClicked()
        {
            this.ContinueClicked?.Invoke();
        }

        private void OnReturnToHubClicked()
        {
            this.ReturnToHubClicked?.Invoke();
        }
    }
}
