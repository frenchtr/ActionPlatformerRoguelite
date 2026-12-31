using PrimeTween;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown
{
    public class AbilityCooldownIndicatorView : MonoBehaviour, IAbilityCooldownIndicatorView
    {
        [SerializeField]
        private Image fillImage;
        [SerializeField]
        private TweenSettings fillTweenSettings = new(0.2f, Ease.OutQuad);

        public void AnimateTo(float readyPercentage)
        {
            readyPercentage = Mathf.Clamp01(readyPercentage);
            Tween.UIFillAmount(this.fillImage, 1 - readyPercentage, this.fillTweenSettings);
        }

        public void SetTo(float readyPercentage)
        {
            readyPercentage = Mathf.Clamp01(readyPercentage);
            Tween.StopAll(this.fillImage);
            this.fillImage.fillAmount = 1 - readyPercentage;
        }

        private void OnDisable()
        {
            Tween.StopAll(this.fillImage);
        }
    }
}
