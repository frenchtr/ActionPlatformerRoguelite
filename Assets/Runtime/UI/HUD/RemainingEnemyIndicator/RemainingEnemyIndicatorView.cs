using TMPro;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RemainingEnemyIndicator
{
    public class RemainingEnemyIndicatorView : MonoBehaviour, IRemainingEnemyIndicatorView
    {
        [SerializeField]
        private CanvasGroup canvasGroup;

        [SerializeField]
        private RectTransform marker;

        [SerializeField]
        private RectTransform arrow;

        [SerializeField]
        private RectTransform badge;

        [SerializeField]
        private TMP_Text countLabel;

        private float badgeDistance = 40f;

        private void Awake()
        {
            if (this.badge != null)
            {
                var distance = this.badge.anchoredPosition.magnitude;
                if (distance > 0.01f)
                {
                    this.badgeDistance = distance;
                }
            }

            this.Hide();
        }

        public void Hide()
        {
            if (this.canvasGroup == null)
            {
                return;
            }

            this.canvasGroup.alpha = 0f;
            this.canvasGroup.blocksRaycasts = false;
            this.canvasGroup.interactable = false;
        }

        public void Show(Vector2 anchoredPosition, float rotationZ, int count)
        {
            if (this.canvasGroup != null)
            {
                this.canvasGroup.alpha = 1f;
                this.canvasGroup.blocksRaycasts = false;
                this.canvasGroup.interactable = false;
            }

            if (this.marker != null)
            {
                this.marker.anchoredPosition = anchoredPosition;
                this.marker.localRotation = Quaternion.identity;
            }

            if (this.arrow != null)
            {
                this.arrow.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            }

            if (this.badge != null)
            {
                this.badge.anchoredPosition = RemainingEnemyIndicatorLayout.InwardOffset(rotationZ, this.badgeDistance);
                this.badge.localRotation = Quaternion.identity;
            }

            if (this.countLabel != null)
            {
                this.countLabel.rectTransform.localRotation = Quaternion.identity;
                this.countLabel.text = Mathf.Max(0, count).ToString();
            }
        }
    }
}
