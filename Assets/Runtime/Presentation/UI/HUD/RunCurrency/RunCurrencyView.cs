using TMPro;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.RunCurrency
{
    public sealed class RunCurrencyView : MonoBehaviour, IRunCurrencyView
    {
        [SerializeField]
        private CanvasGroup canvasGroup;

        [SerializeField]
        private TMP_Text goldLabel;

        [SerializeField]
        private TMP_Text metaCurrencyLabel;

        public void SetGold(int balance)
        {
            if (this.goldLabel == null)
            {
                return;
            }

            this.goldLabel.text = $"Gold: {Mathf.Max(0, balance)}";
        }

        public void SetMetaCurrency(int balance)
        {
            if (this.metaCurrencyLabel == null)
            {
                return;
            }

            this.metaCurrencyLabel.text = $"Currency: {Mathf.Max(0, balance)}";
        }

        public void SetVisible(bool visible)
        {
            if (this.canvasGroup == null)
            {
                return;
            }

            this.canvasGroup.alpha = visible ? 1f : 0f;
            this.canvasGroup.interactable = false;
            this.canvasGroup.blocksRaycasts = false;
        }
    }
}
