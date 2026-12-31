using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// PROTOTYPE: boots the throwaway ability switcher in Play Mode.
    /// Question: do Skyfall, Grapple, Shadowstep, and Flickering Waltz feel right in a fight?
    /// </summary>
    public sealed class PrototypeAbilityBootstrap : MonoBehaviour
    {
        private AbilityCasterModule caster;
        private float retry;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<PrototypeAbilityBootstrap>() != null)
            {
                return;
            }

            var host = new GameObject("PROTOTYPE Ability Verbs");
            DontDestroyOnLoad(host);
            host.AddComponent<PrototypeAbilityBootstrap>();
        }

        private void Update()
        {
            this.HandleCycle();
            this.retry -= UnityEngine.Time.unscaledDeltaTime;
            if (this.caster == null && this.retry <= 0f)
            {
                this.retry = 0.25f;
                this.caster = FindAnyObjectByType<AbilityCasterModule>();
            }

            if (this.caster == null)
            {
                PrototypeAbilityRuntime.SetPhase("waiting", "no player caster yet");
                return;
            }

            if (this.caster.EquippedAbilityId != PrototypeAbilityRuntime.SelectedId)
            {
                PrototypeAbilityRuntime.ClearTransient(this.caster.gameObject);
                this.caster.ActiveAbility?.CancelCast(includeActive: true);
                this.EquipSelected();
            }

            this.RefreshOverlayDetail();
            PrototypeAbilityIcons.ApplyToHud();
        }

        private void OnGUI()
        {
            const int width = 460;
            GUI.Box(new Rect(12f, 12f, width, 148f), "PROTOTYPE ability verbs");
            GUI.Label(new Rect(24f, 36f, width - 24f, 22f), "Question: do these four verbs feel right in a fight?");
            GUI.Label(new Rect(24f, 58f, width - 24f, 22f), "[ / ] cycle    Ability casts    Skyfall aim: left/right");
            GUI.Label(new Rect(24f, 80f, width - 24f, 22f), "Selected: " + SelectedLabel());
            GUI.Label(new Rect(24f, 102f, width - 24f, 22f), "Phase: " + PrototypeAbilityRuntime.Phase);
            GUI.Label(new Rect(24f, 124f, width - 24f, 22f), PrototypeAbilityRuntime.Detail);

            var icon = PrototypeAbilityIcons.CurrentSprite;
            if (icon != null && icon.texture != null)
            {
                GUI.DrawTexture(new Rect(width + 20f, 12f, 72f, 72f), icon.texture, ScaleMode.ScaleToFit);
            }
        }

        private static string SelectedLabel()
        {
            if (PrototypeAbilityRuntime.SelectedId != PrototypeAbilityRuntime.ShadowstepId)
            {
                return PrototypeAbilityRuntime.SelectedName;
            }

            return PrototypeAbilityRuntime.ShadowstepStage == PrototypeShadowstepDelivery.StrikeStage
                ? "Shadowstep — Strike"
                : "Shadowstep — Veil";
        }

        private void HandleCycle()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            var delta = 0;
            if (keyboard.leftBracketKey.wasPressedThisFrame)
            {
                delta = -1;
            }
            else if (keyboard.rightBracketKey.wasPressedThisFrame)
            {
                delta = 1;
            }

            if (delta == 0)
            {
                return;
            }

            var count = PrototypeAbilityRuntime.AbilityIds.Length;
            PrototypeAbilityRuntime.SelectedIndex = (PrototypeAbilityRuntime.SelectedIndex + delta + count) % count;
            if (this.caster != null)
            {
                PrototypeAbilityRuntime.ClearTransient(this.caster.gameObject);
                this.caster.ActiveAbility?.CancelCast(includeActive: true);
                this.EquipSelected();
            }
        }

        private void EquipSelected()
        {
            PrototypeAbilityRuntime.ClearTransient(this.caster.gameObject);
            this.caster.ActiveAbility?.CancelCast(includeActive: true);
            var ability = PrototypeAbilityFactory.Create(
                PrototypeAbilityRuntime.SelectedId,
                this.caster.AbilitiesRoot);
            this.caster.AdoptAbility(ability);
            PrototypeAbilityRuntime.SetPhase("ready", PrototypeAbilityRuntime.SelectedName + " equipped");
        }

        private void RefreshOverlayDetail()
        {
            var ability = this.caster.ActiveAbility;
            if (ability == null)
            {
                return;
            }

            var mana = this.caster.GetComponent<IHasMana>()?.Mana;
            var manaText = mana != null ? mana.Current.Value.ToString("0") : "?";
            if (ability.ChargeCost != null)
            {
                PrototypeAbilityRuntime.Detail =
                    $"charges {ability.ChargeCost.Charges}/{ability.ChargeCost.MaxCharges}  mana {manaText}  stealth={PrototypeAbilityRuntime.HidesPlayerFromEnemies}";
                return;
            }

            var cooldown = ability.CooldownCost != null ? ability.CooldownCost.Remaining : 0f;
            if (PrototypeAbilityRuntime.Phase == "ready" || string.IsNullOrEmpty(PrototypeAbilityRuntime.Detail))
            {
                PrototypeAbilityRuntime.Detail =
                    $"cd {cooldown:0.00}  mana {manaText}  stealth={PrototypeAbilityRuntime.HidesPlayerFromEnemies}  stage={PrototypeAbilityRuntime.ShadowstepStage}";
            }
        }
    }
}
