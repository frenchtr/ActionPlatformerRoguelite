using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HealthBar;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.BossHealthBar
{
    public class BossHealthBarView : HealthBarView, IBossHealthBarView
    {
        [SerializeField]
        private TMP_Text nameLabel;
        [SerializeField]
        private CanvasGroup canvasGroup;

        public void SetName(string bossName)
        {
            if (this.nameLabel != null)
            {
                this.nameLabel.text = bossName ?? string.Empty;
            }
        }

        public void Show(bool visible)
        {
            if (this.canvasGroup == null)
            {
                this.canvasGroup = this.GetComponent<CanvasGroup>();
            }

            if (this.canvasGroup == null)
            {
                return;
            }

            this.canvasGroup.alpha = visible ? 1f : 0f;
            this.canvasGroup.interactable = visible;
            this.canvasGroup.blocksRaycasts = visible;
        }
    }
}
