using TMPro;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingEnemyIndicator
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

        private float badgeGap = 20f;

        private void Awake()
        {
            if (this.arrow != null && this.badge != null)
            {
                var baseCenter = this.arrow.anchoredPosition + BaseFromPivot(this.arrow);
                var inwardWhenUp = new Vector2(0f, -1f);
                this.badgeGap = Vector2.Dot(this.badge.anchoredPosition - baseCenter, inwardWhenUp);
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
                var pivot = this.arrow != null ? this.arrow.anchoredPosition : Vector2.zero;
                var baseFromPivot = this.arrow != null ? BaseFromPivot(this.arrow) : Vector2.zero;
                this.badge.anchoredPosition = RemainingEnemyIndicatorLayout.BadgeAnchoredPosition(
                    pivot,
                    baseFromPivot,
                    rotationZ,
                    this.badgeGap);
                this.badge.localRotation = Quaternion.identity;
            }

            if (this.countLabel != null)
            {
                this.countLabel.rectTransform.localRotation = Quaternion.identity;
                this.countLabel.text = Mathf.Max(0, count).ToString();
            }
        }

        private static Vector2 BaseFromPivot(RectTransform arrow)
        {
            var rect = arrow.rect;
            return new Vector2(rect.center.x, rect.yMin);
        }
    }
}
