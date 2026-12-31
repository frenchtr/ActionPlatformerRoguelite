using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker
{
    /// <summary>
    /// One condition icon. The prefab owns the art; the tracker only fills in the sprite, stack, and elapsed sweep.
    /// </summary>
    public sealed class ConditionIconView : MonoBehaviour
    {
        [SerializeField]
        private Image icon;

        [SerializeField]
        private Image duration;

        [SerializeField]
        private TMP_Text stackCount;

        private Sprite fallbackIcon;
        private bool fallbackReady;

        public RectTransform Rect => (RectTransform)this.transform;

        private void Awake()
        {
            this.RememberFallback();
        }

        public void Present(Sprite sprite, int stacks, float elapsedFill)
        {
            if (this.icon != null)
            {
                this.RememberFallback();
                this.icon.sprite = sprite != null ? sprite : this.fallbackIcon;
                this.icon.enabled = this.icon.sprite != null;
            }

            if (this.stackCount != null)
            {
                this.stackCount.text = stacks.ToString();
            }

            this.SetElapsedFill(elapsedFill);
        }

        public void SetElapsedFill(float elapsedFill)
        {
            if (this.duration == null)
            {
                return;
            }

            this.duration.fillAmount = Mathf.Clamp01(elapsedFill);
        }

        private void RememberFallback()
        {
            if (this.fallbackReady || this.icon == null)
            {
                return;
            }

            this.fallbackIcon = this.icon.sprite;
            this.fallbackReady = true;
        }
    }
}
