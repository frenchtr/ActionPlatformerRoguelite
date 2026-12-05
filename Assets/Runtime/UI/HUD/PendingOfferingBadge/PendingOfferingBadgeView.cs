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

        public event Action Clicked;

        private void Awake()
        {
            if (this.button != null)
            {
                this.button.onClick.AddListener(this.OnClicked);
            }

            this.SetPendingCount(0);
        }

        private void OnDestroy()
        {
            if (this.button != null)
            {
                this.button.onClick.RemoveListener(this.OnClicked);
            }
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

        private void OnClicked()
        {
            this.Clicked?.Invoke();
        }
    }
}
