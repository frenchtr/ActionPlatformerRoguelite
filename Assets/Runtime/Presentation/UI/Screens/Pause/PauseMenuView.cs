using System;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause
{
    public sealed class PauseMenuView : MonoBehaviour, IPauseMenuView
    {
        [SerializeField]
        private GameObject root;

        [SerializeField]
        private GameObject actionsRoot;

        [SerializeField]
        private TMP_Text title;

        [SerializeField]
        private RectTransform card;

        [SerializeField]
        private Vector2 actionsCardSize = new Vector2(560f, 312f);

        [SerializeField]
        private Button resumeButton;

        [SerializeField]
        private Button settingsButton;

        [SerializeField]
        private Button returnHomeButton;

        public event Action ResumeClicked;

        public event Action SettingsClicked;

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

            if (this.settingsButton != null)
            {
                this.settingsButton.onClick.AddListener(this.OnSettingsClicked);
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

            if (this.settingsButton != null)
            {
                this.settingsButton.onClick.RemoveListener(this.OnSettingsClicked);
            }

            if (this.returnHomeButton != null)
            {
                this.returnHomeButton.onClick.RemoveListener(this.OnReturnHomeClicked);
            }
        }

        public void Show(bool showReturnHome)
        {
            if (this.actionsRoot != null)
            {
                this.actionsRoot.SetActive(true);
            }

            if (this.title != null)
            {
                this.title.text = "Paused";
            }

            if (this.card != null)
            {
                this.card.sizeDelta = this.actionsCardSize;
            }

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

        public void HideActions()
        {
            if (this.actionsRoot != null)
            {
                this.actionsRoot.SetActive(false);
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (this.resumeButton != null)
            {
                this.resumeButton.interactable = interactable;
            }

            if (this.settingsButton != null)
            {
                this.settingsButton.interactable = interactable;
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

            var settingsSelectable = this.settingsButton != null && this.settingsButton.gameObject.activeSelf
                ? this.settingsButton
                : null;
            var homeSelectable = showReturnHome
                && this.returnHomeButton != null
                && this.returnHomeButton.gameObject.activeSelf
                    ? this.returnHomeButton
                    : null;
            var belowResume = settingsSelectable != null ? settingsSelectable : homeSelectable;

            this.resumeButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnDown = belowResume,
                selectOnRight = belowResume,
            };

            if (this.settingsButton != null)
            {
                this.settingsButton.navigation = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = this.resumeButton,
                    selectOnDown = homeSelectable,
                    selectOnLeft = this.resumeButton,
                    selectOnRight = homeSelectable,
                };
            }

            if (this.returnHomeButton == null)
            {
                return;
            }

            var aboveHome = settingsSelectable != null ? settingsSelectable : this.resumeButton;
            this.returnHomeButton.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = aboveHome,
                selectOnLeft = aboveHome,
            };
        }

        private void OnResumeClicked()
        {
            this.ResumeClicked?.Invoke();
        }

        private void OnSettingsClicked()
        {
            this.SettingsClicked?.Invoke();
        }

        private void OnReturnHomeClicked()
        {
            this.ReturnHomeClicked?.Invoke();
        }
    }
}
