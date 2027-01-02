using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE: paints the Ability HUD with the Smite fantasy icon while the
    /// throwaway Ability is equipped. The production catalog does not list it.
    /// </summary>
    public sealed class PrototypeSmiteHud : MonoBehaviour
    {
        private AbilityCasterModule caster;
        private AbilityCooldownIndicatorView view;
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
            }

            if (this.caster == null || this.view == null)
            {
                return;
            }

            if (this.caster.EquippedAbilityId != PrototypeSmiteIds.AbilityId)
            {
                return;
            }

            var icon = PrototypeSmiteRuntime.AbilityIcon;
            if (icon != null)
            {
                this.view.SetAbilityIcons(icon, icon);
            }
        }
    }
}
