using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown
{
    public class AbilityCooldownIndicatorView : MonoBehaviour, IAbilityCooldownIndicatorView
    {
        [SerializeField]
        private Image fillImage;
        [SerializeField]
        private TMP_Text chargeCountLabel;
        [SerializeField]
        private Image iconImage;
        [SerializeField]
        private Sprite stageOneIcon;
        [SerializeField]
        private Sprite stageTwoIcon;
        [SerializeField]
        private TweenSettings fillTweenSettings = new(0.2f, Ease.OutQuad);
        [SerializeField]
        [Range(0f, 1f)]
        private float cooldownDimAlpha = 0.9f;
        [SerializeField]
        [Range(0f, 1f)]
        private float slightDimAlpha = 0.35f;

        public void AnimateTo(float readyPercentage)
        {
            readyPercentage = Mathf.Clamp01(readyPercentage);
            Tween.UIFillAmount(this.fillImage, 1 - readyPercentage, this.fillTweenSettings);
        }

        public void SetTo(float readyPercentage)
        {
            readyPercentage = Mathf.Clamp01(readyPercentage);
            if (this.fillImage == null)
            {
                return;
            }

            Tween.StopAll(this.fillImage);
            this.fillImage.fillAmount = 1 - readyPercentage;
        }

        public void SetClockDim(AbilityClockDim dim)
        {
            if (this.fillImage == null)
            {
                return;
            }

            var color = this.fillImage.color;
            color.a = dim switch
            {
                AbilityClockDim.None => 0f,
                AbilityClockDim.Slight => this.slightDimAlpha,
                _ => this.cooldownDimAlpha,
            };
            this.fillImage.color = color;
        }

        public void SetChargeCountVisible(bool visible)
        {
            if (this.chargeCountLabel == null)
            {
                return;
            }

            this.chargeCountLabel.gameObject.SetActive(visible);
        }

        public void SetChargeCount(int charges)
        {
            if (this.chargeCountLabel == null)
            {
                return;
            }

            this.chargeCountLabel.text = Mathf.Max(0, charges).ToString();
        }

        public void SetAbilityIcons(Sprite stageOne, Sprite stageTwo)
        {
            this.stageOneIcon = stageOne;
            this.stageTwoIcon = stageTwo != null ? stageTwo : stageOne;
            this.SetStageIcon(1);
        }

        public Sprite CurrentIcon => this.iconImage != null ? this.iconImage.sprite : null;

        public Image IconImage => this.iconImage;

        public Image FillImage => this.fillImage;

        public void SetStageIcon(int stage)
        {
            if (this.iconImage == null)
            {
                return;
            }

            var sprite = stage >= 2 ? this.stageTwoIcon : this.stageOneIcon;
            if (sprite != null)
            {
                this.iconImage.sprite = sprite;
                this.iconImage.preserveAspect = true;
                this.iconImage.color = Color.white;
            }
        }

        private void OnDisable()
        {
            if (this.fillImage != null)
            {
                Tween.StopAll(this.fillImage);
            }
        }
    }
}
