using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown
{
    /// <summary>
    /// Ability button press, hold, and release while Smite is equipped.
    /// Hold fill shows reserved mana toward the next Stack.
    /// </summary>
    public sealed class SmiteHudFeedback : MonoBehaviour
    {
        private AbilityCasterModule caster;
        private AbilityCooldownIndicatorView view;
        private Image icon;
        private Image fill;
        private RectTransform iconRect;
        private Vector3 restScale = Vector3.one;
        private Color restColor = Color.white;
        private bool wasChanneling;
        private float punch;

        public void Bind(AbilityCasterModule casterModule, AbilityCooldownIndicatorView indicatorView)
        {
            this.caster = casterModule;
            this.view = indicatorView;
            this.BindIcon();
        }

        private void LateUpdate()
        {
            if (this.caster == null || this.view == null)
            {
                return;
            }

            if (this.caster.EquippedAbilityId != SignatureAbilityIds.Smite)
            {
                this.ResetIcon();
                this.wasChanneling = false;
                return;
            }

            this.BindIcon();
            if (this.icon == null)
            {
                return;
            }

            var ability = this.caster.ActiveAbility;
            var channeling = ability != null && ability.State == AbilityState.Channeling;
            if (channeling && !this.wasChanneling)
            {
                this.punch = 1f;
            }
            else if (!channeling && this.wasChanneling)
            {
                this.punch = 1f;
            }

            this.wasChanneling = channeling;
            this.punch = Mathf.MoveTowards(this.punch, 0f, Time.unscaledDeltaTime * 4.5f);

            if (channeling)
            {
                var infusion = SmiteRules.FindInfusion(this.caster.gameObject);
                var reserved = infusion != null ? infusion.ReservedMana / SmiteRules.ManaPerStack : 0f;
                var pulse = 1.06f + (0.05f * Mathf.Sin(Time.unscaledTime * 10f));
                this.iconRect.localScale = this.restScale * (pulse + (0.08f * this.punch));
                this.icon.color = Color.Lerp(this.restColor, new Color(1f, 0.9f, 0.45f, 1f), 0.55f + (0.35f * reserved));
                this.view.SetClockDim(AbilityClockDim.Slight);
                if (this.fill != null)
                {
                    this.fill.fillAmount = Mathf.Clamp01(reserved);
                }

                return;
            }

            if (this.punch > 0f)
            {
                this.iconRect.localScale = this.restScale * (1f + (0.12f * this.punch));
                this.icon.color = Color.Lerp(this.restColor, new Color(1f, 0.96f, 0.75f, 1f), this.punch);
                this.PaintCooldown();
                return;
            }

            this.ResetIcon();
            this.PaintCooldown();
        }

        private void PaintCooldown()
        {
            var cooldown = this.caster.ActiveAbility != null ? this.caster.ActiveAbility.Cooldown : null;
            var ready = cooldown != null ? cooldown.GetReadyPercentage() : 1f;
            this.view.SetClockDim(ready < 0.999f ? AbilityClockDim.Cooldown : AbilityClockDim.None);
            this.view.SetTo(ready);
        }

        private void BindIcon()
        {
            if (this.view == null || this.icon != null)
            {
                return;
            }

            this.icon = this.view.IconImage;
            this.fill = this.view.FillImage;
            if (this.icon == null)
            {
                return;
            }

            this.iconRect = this.icon.rectTransform;
            this.restScale = this.iconRect.localScale;
            this.restColor = this.icon.color;
        }

        private void ResetIcon()
        {
            if (this.iconRect != null)
            {
                this.iconRect.localScale = this.restScale;
            }

            if (this.icon != null)
            {
                this.icon.color = this.restColor;
            }
        }
    }
}
