using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Pause
{
    public sealed class PauseMenuView : MonoBehaviour, IPauseMenuView
    {
        [SerializeField]
        private GameObject root;

        [SerializeField]
        private Button resumeButton;

        [SerializeField]
        private Button returnHomeButton;

        public event Action ResumeClicked;

        public event Action ReturnHomeClicked;

        private void Awake()
        {
            if (this.root == null)
            {
                this.root = this.gameObject;
            }
        }

        private void OnEnable()
        {
            if (this.resumeButton != null)
            {
                this.resumeButton.onClick.AddListener(this.OnResumeClicked);
            }

            if (this.returnHomeButton != null)
            {
                this.returnHomeButton.onClick.AddListener(this.OnReturnHomeClicked);
            }
        }

        private void OnDisable()
        {
            if (this.resumeButton != null)
            {
                this.resumeButton.onClick.RemoveListener(this.OnResumeClicked);
            }

            if (this.returnHomeButton != null)
            {
                this.returnHomeButton.onClick.RemoveListener(this.OnReturnHomeClicked);
            }
        }

        public void Show(bool showReturnHome)
        {
            if (this.returnHomeButton != null)
            {
                this.returnHomeButton.gameObject.SetActive(showReturnHome);
            }

            this.SetInteractable(true);

            // Activate the panel before reading activeInHierarchy / wiring nav.
            if (this.root != null)
            {
                this.root.SetActive(true);
            }

            this.WireControllerNavigation(showReturnHome);
            UIScreenFocus.SelectFirst(this);
        }

        public void Hide()
        {
            this.SetInteractable(true);

            if (this.root != null && this.root != this.gameObject)
            {
                this.root.SetActive(false);
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (this.resumeButton != null)
            {
                this.resumeButton.interactable = interactable;
            }

            if (this.returnHomeButton != null)
            {
                this.returnHomeButton.interactable = interactable;
            }
        }

        private void WireControllerNavigation(bool showReturnHome)
        {
            if (this.resumeButton == null)
            {
                return;
            }

            var homeSelectable = showReturnHome
                && this.returnHomeButton != null
                && this.returnHomeButton.gameObject.activeSelf
                    ? this.returnHomeButton
                    : null;

            this.resumeButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnDown = homeSelectable,
                selectOnRight = homeSelectable,
            };

            if (this.returnHomeButton == null)
            {
                return;
            }

            this.returnHomeButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = this.resumeButton,
                selectOnLeft = this.resumeButton,
            };
        }

        private void OnResumeClicked()
        {
            this.ResumeClicked?.Invoke();
        }

        private void OnReturnHomeClicked()
        {
            this.ReturnHomeClicked?.Invoke();
        }
    }
}
