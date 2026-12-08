using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.PendingOfferingBadge
{
    public class PendingOfferingBadgeView : MonoBehaviour, IPendingOfferingBadgeView
    {
        [SerializeField]
        private CanvasGroup canvasGroup;
        [SerializeField]
        private Button button;
        [SerializeField]
        private TMP_Text countLabel;

        [SerializeField]
        private TMP_Text bindingLabel;

        [SerializeField]
        private GameObject bindingRoot;

        public event Action Clicked;

        private bool clickHooked;

        private void Awake()
        {
            this.HookClick();
            this.SetPendingCount(0);
        }

        private void OnEnable()
        {
            this.HookClick();
        }

        private void OnDestroy()
        {
            this.UnhookClick();
        }

        private void HookClick()
        {
            if (this.clickHooked || this.button == null)
            {
                return;
            }

            this.button.onClick.AddListener(this.OnClicked);
            this.clickHooked = true;
        }

        private void UnhookClick()
        {
            if (!this.clickHooked || this.button == null)
            {
                return;
            }

            this.button.onClick.RemoveListener(this.OnClicked);
            this.clickHooked = false;
        }

        public void SetPendingCount(int count)
        {
            var visible = count > 0;

            if (this.canvasGroup != null)
            {
                this.canvasGroup.alpha = visible ? 1f : 0f;
                this.canvasGroup.blocksRaycasts = visible;
                this.canvasGroup.interactable = visible;
            }

            if (this.countLabel != null)
            {
                this.countLabel.text = count > 99 ? "99+" : Mathf.Max(0, count).ToString();
            }

            if (this.button != null)
            {
                this.button.interactable = visible;
            }
        }

        public void SetBindingPrompt(string prompt)
        {
            var visible = !string.IsNullOrEmpty(prompt);
            if (this.bindingLabel != null && visible)
            {
                this.bindingLabel.text = prompt;
            }

            if (this.bindingRoot != null)
            {
                this.bindingRoot.SetActive(visible);
                return;
            }

            if (this.bindingLabel != null)
            {
                this.bindingLabel.gameObject.SetActive(visible);
            }
        }

        private void OnClicked()
        {
            this.Clicked?.Invoke();
        }
    }
}
