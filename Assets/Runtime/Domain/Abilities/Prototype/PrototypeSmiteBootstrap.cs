using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.Prototype
{
    /// <summary>
    /// PROTOTYPE: boots Smite in Play Mode.
    /// Question: does infuse-then-dump holy weapon Smite feel righteous and impactful?
    /// </summary>
    public sealed class PrototypeSmiteBootstrap : MonoBehaviour
    {
        private AbilityCasterModule caster;
        private PrototypeSmiteHitRelay relay;
        private PrototypeSmiteGlow glow;
        private PrototypeSmiteAudio audio;
        private bool wasChanneling;
        private float retry;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<PrototypeSmiteBootstrap>() != null)
            {
                return;
            }

            var host = new GameObject("PROTOTYPE Smite Ability");
            DontDestroyOnLoad(host);
            host.AddComponent<PrototypeSmiteBootstrap>();
        }

        private void Update()
        {
            this.retry -= UnityEngine.Time.unscaledDeltaTime;
            if (this.caster == null && this.retry <= 0f)
            {
                this.retry = 0.25f;
                this.caster = FindAnyObjectByType<AbilityCasterModule>();
            }

            if (this.caster == null)
            {
                PrototypeSmiteRuntime.Phase = "waiting";
                PrototypeSmiteRuntime.Detail = "no player caster yet";
                return;
            }

            if (this.caster.EquippedAbilityId != PrototypeSmiteIds.AbilityId)
            {
                this.Equip();
            }

            this.EnsureRelay();
            this.RefreshChannel();
            this.RefreshGlow();
            this.RefreshOverlay();
        }

        private void OnGUI()
        {
            const int width = 520;
            const float top = 168f;
            GUI.Box(new Rect(8f, top, width, 136f), "PROTOTYPE Smite Ability");
            GUI.Label(new Rect(16f, top + 20f, width - 16f, 18f), "Hold to charge. Early release refunds reserved mana.");
            GUI.Label(new Rect(16f, top + 38f, width - 16f, 18f), "Phase: " + PrototypeSmiteRuntime.Phase);
            GUI.Label(new Rect(16f, top + 56f, width - 16f, 18f), PrototypeSmiteRuntime.Detail);
            GUI.Label(new Rect(16f, top + 74f, width - 16f, 18f), "Last burst: " + PrototypeSmiteRuntime.LastBurst);
            GUI.Label(
                new Rect(16f, top + 92f, width - 16f, 18f),
                $"reserved {PrototypeSmiteRuntime.ReservedMana:0}/{PrototypeSmiteRuntime.ManaPerStack:0}  button {PrototypeSmiteRuntime.ButtonPhase}  sfx {PrototypeSmiteRuntime.LastSfx}");
            GUI.Label(
                new Rect(16f, top + 110f, width - 16f, 18f),
                $"burst {PrototypeSmiteDamage.BaselineBurst:0}+{PrototypeSmiteDamage.BurstPerExtraStack:0}/extra    untyped (Solar later)");
        }

        private void Equip()
        {
            this.caster.ActiveAbility?.Cancel(includeActive: true);
            var ability = PrototypeSmiteFactory.Create(this.caster.AbilitiesRoot);
            this.caster.AdoptAbility(ability);
            PrototypeSmiteRuntime.ReservedMana = 0f;
            PrototypeSmiteRuntime.Phase = "ready";
            PrototypeSmiteRuntime.Detail = "Smite equipped";
        }

        private void EnsureRelay()
        {
            var weapon = this.caster.GetComponent<WeaponModule>()
                ?? this.caster.GetComponentInParent<WeaponModule>();
            if (weapon == null)
            {
                return;
            }

            if (this.relay == null)
            {
                this.relay = this.caster.gameObject.GetComponent<PrototypeSmiteHitRelay>()
                    ?? this.caster.gameObject.AddComponent<PrototypeSmiteHitRelay>();
                this.relay.Bind(this.caster.SignalBus, weapon);
            }
        }

        private void RefreshChannel()
        {
            if (this.audio == null)
            {
                this.audio = PrototypeSmiteAudio.Ensure(this.gameObject);
            }

            var ability = this.caster.ActiveAbility;
            var channeling = ability != null && ability.State == AbilityState.Channeling;
            var reserved = PrototypeSmiteRuntime.ReservedMana;
            if (this.wasChanneling && !channeling)
            {
                var infusion = ability != null ? ability.GetComponent<PrototypeSmiteDelivery>() : null;
                infusion?.RefundIfNeeded(this.caster.gameObject);
            }

            var stacks = PrototypeSmiteRuntime.CountStacks(this.caster.gameObject);
            this.audio.SetCharging(channeling, stacks, reserved);
            this.wasChanneling = channeling;
        }

        private void RefreshGlow()
        {
            if (this.glow == null)
            {
                this.glow = this.gameObject.GetComponent<PrototypeSmiteGlow>()
                    ?? this.gameObject.AddComponent<PrototypeSmiteGlow>();
            }

            var stacks = PrototypeSmiteRuntime.CountStacks(this.caster.gameObject);
            var charging = this.caster.ActiveAbility != null
                && this.caster.ActiveAbility.State == AbilityState.Channeling;
            this.glow.Refresh(this.caster.gameObject, stacks, charging);
        }

        private void RefreshOverlay()
        {
            var ability = this.caster.ActiveAbility;
            var mana = PrototypeSmiteRuntime.ReadMana(this.caster.gameObject);
            var stacks = PrototypeSmiteRuntime.CountStacks(this.caster.gameObject);
            var state = ability != null ? ability.State.ToString() : "?";
            if (ability != null && ability.State == AbilityState.Channeling)
            {
                PrototypeSmiteRuntime.Phase = "channeling";
            }
            else if (stacks > 0 && PrototypeSmiteRuntime.Phase != "dumped")
            {
                PrototypeSmiteRuntime.Phase = "infused";
            }
            else if (stacks <= 0 && PrototypeSmiteRuntime.Phase != "dumped")
            {
                PrototypeSmiteRuntime.Phase = "ready";
            }

            PrototypeSmiteRuntime.Detail =
                $"state {state}  mana {mana:0}  stacks {stacks}  glow={(stacks > 0 || (ability != null && ability.State == AbilityState.Channeling) ? "on" : "off")}";
        }
    }
}
