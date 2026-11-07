using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.AbilityCooldown
{
    public class AbilityCooldownView : MonoBehaviour, IAbilityCooldownView
    {
        [SerializeField]
        private Image fillImage;
        [SerializeField]
        private TweenSettings fillTweenSettings = new(0.2f, Ease.OutQuad);

        public void AnimateTo(float readyPercentage)
        {
            readyPercentage = Mathf.Clamp01(readyPercentage);
            Tween.UIFillAmount(this.fillImage, readyPercentage, this.fillTweenSettings);
        }

        public void SetTo(float readyPercentage)
        {
            readyPercentage = Mathf.Clamp01(readyPercentage);
            Tween.StopAll(this.fillImage);
            this.fillImage.fillAmount = readyPercentage;
        }

        private void OnDisable()
        {
            Tween.StopAll(this.fillImage);
        }
    }
}
