using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown;
using UnityEngine;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE: paints the Ability HUD with the Smite fantasy icon and
    /// press / hold / release feedback while the throwaway Ability is equipped.
    /// </summary>
    public sealed class PrototypeSmiteHud : MonoBehaviour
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
        private float retry;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<PrototypeSmiteHud>() != null)
            {
                return;
            }

            var host = new GameObject("PROTOTYPE Smite HUD");
            DontDestroyOnLoad(host);
            host.AddComponent<PrototypeSmiteHud>();
        }

        private void Update()
        {
            this.retry -= UnityEngine.Time.unscaledDeltaTime;
            if ((this.caster == null || this.view == null) && this.retry <= 0f)
            {
                this.retry = 0.25f;
                this.caster ??= FindAnyObjectByType<AbilityCasterModule>();
                this.view ??= FindAnyObjectByType<AbilityCooldownIndicatorView>();
                this.BindIcon();
            }

            if (this.caster == null || this.view == null)
            {
                return;
            }

            if (this.caster.EquippedAbilityId != PrototypeSmiteIds.AbilityId)
            {
                return;
            }

            var iconSprite = PrototypeSmiteRuntime.AbilityIcon;
            if (iconSprite != null)
            {
                this.view.SetAbilityIcons(iconSprite, iconSprite);
            }
        }

        private void LateUpdate()
        {
            if (this.caster == null || this.view == null || this.icon == null)
            {
                return;
            }

            if (this.caster.EquippedAbilityId != PrototypeSmiteIds.AbilityId)
            {
                this.ResetIcon();
                return;
            }

            var channeling = this.caster.ActiveAbility != null
                && this.caster.ActiveAbility.State == AbilityState.Channeling;
            if (channeling && !this.wasChanneling)
            {
                this.punch = 1f;
                PrototypeSmiteRuntime.ButtonPhase = "press";
            }
            else if (!channeling && this.wasChanneling)
            {
                this.punch = 1f;
                PrototypeSmiteRuntime.ButtonPhase = "release";
            }
            else if (channeling)
            {
                PrototypeSmiteRuntime.ButtonPhase = "hold";
            }
            else if (this.punch <= 0f)
            {
                PrototypeSmiteRuntime.ButtonPhase = "idle";
            }

            this.wasChanneling = channeling;
            this.punch = Mathf.MoveTowards(this.punch, 0f, UnityEngine.Time.unscaledDeltaTime * 4.5f);

            if (channeling)
            {
                var reserved = PrototypeSmiteRuntime.ReservedMana / PrototypeSmiteRuntime.ManaPerStack;
                var pulse = 1.06f + (0.05f * Mathf.Sin(UnityEngine.Time.unscaledTime * 10f));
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
            if (this.view == null)
            {
                return;
            }

            var field = typeof(AbilityCooldownIndicatorView).GetField(
                "iconImage",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            this.icon = field != null ? field.GetValue(this.view) as Image : null;
            var fillField = typeof(AbilityCooldownIndicatorView).GetField(
                "fillImage",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            this.fill = fillField != null ? fillField.GetValue(this.view) as Image : null;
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
