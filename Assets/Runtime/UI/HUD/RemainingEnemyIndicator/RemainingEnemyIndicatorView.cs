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
        private RectTransform badge;

        [SerializeField]
        private TMP_Text countLabel;

        private void Awake()
        {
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
                this.marker.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            }

            if (this.badge != null)
            {
                this.badge.localRotation = Quaternion.Euler(0f, 0f, -rotationZ);
            }

            if (this.countLabel != null)
            {
                this.countLabel.text = Mathf.Max(0, count).ToString();
            }
        }
    }
}
