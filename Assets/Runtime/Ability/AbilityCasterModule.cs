using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// Character sim bridge: maps AbilityDown/Held to trigger Pull/Release, ticks the active ability,
    /// and exposes <see cref="IAbilityLoadout"/> / <see cref="IHasAbilityCooldown"/> for offerings and HUD.
    /// </summary>
    public class AbilityCasterModule : CharacterModule, IHasAbilityCooldown, IAbilityLoadout, IDamageSource
    {
        [Header("Ability")]
        [SerializeField]
        private Ability ability;

        [SerializeField]
        private Transform abilitiesRoot;

        [Header("Cooldown defaults")]
        [SerializeField]
        private float cooldownDuration = 3f;

        [Header("Pulse defaults (used when bootstrapping SignaturePulse)")]
        [SerializeField]
        private float damage = 40f;

        [SerializeField]
        private float radius = 2.5f;

        [SerializeField]
        private float heightOffset = 1f;

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private Color pulseColor = new(0.35f, 0.85f, 1f, 0.55f);

        [SerializeField]
        private float pulseFeedbackDuration = 0.35f;

        [Header("Dependencies")]
        [SerializeField]
        private ScriptableSignalBus signalBus;

        private bool abilityHeld;
        private bool isEvolved;
        private float baselineCooldownDuration = -1f;

        public override int Priority => 35;

        public ISignalBus SignalBus => this.signalBus;

        public Ability ActiveAbility => this.ability;

        /// <summary>Cooldown timer for the equipped ability (smoke scripts / debug).</summary>
        public IAbilityCooldown Ability => this.AbilityCooldown;

        public IAbilityCooldown AbilityCooldown => this.ability?.CooldownCost;

        public IAbilityCooldown Cooldown => this.AbilityCooldown;

        public float CooldownDuration =>
            this.ability?.CooldownCost?.Duration ?? this.cooldownDuration;

        public bool IsEvolved => this.isEvolved;

        private void Awake()
        {
            this.ResolveAbility();
            this.CaptureBaselineCooldown();
            this.ability?.BindCaster(this);
        }

        public void Evolve(float cooldownReduction)
        {
            if (this.isEvolved)
            {
                return;
            }

            this.isEvolved = true;
            var next = Mathf.Max(0.5f, this.CooldownDuration - Mathf.Max(0f, cooldownReduction));
            this.SetCooldownDuration(next);
        }

        public void SetCooldownDuration(float duration)
        {
            this.CaptureBaselineCooldown();
            this.cooldownDuration = Mathf.Max(0f, duration);
            this.ability?.CooldownCost?.SetDuration(this.cooldownDuration);
        }

        public void Reset()
        {
            this.CaptureBaselineCooldown();
            this.isEvolved = false;
            this.cooldownDuration = Mathf.Max(0f, this.baselineCooldownDuration);
            this.ability?.CooldownCost?.SetDuration(this.cooldownDuration);
            this.ability?.CooldownCost?.ResetCooldown();
        }

        public void ConvertManaCostToHealthCost()
        {
            this.ResolveAbility();
            this.ability?.ConvertManaCostToHealthCost();
        }

        public void SetSpendsHealthInsteadOfMana(bool spendHealth)
        {
            this.ResolveAbility();
            this.ability?.SetSpendsHealthInsteadOfMana(spendHealth);
        }

        private void CaptureBaselineCooldown()
        {
            if (this.baselineCooldownDuration >= 0f)
            {
                return;
            }

            this.baselineCooldownDuration = this.cooldownDuration;
        }

        /// <summary>Attempts to activate the equipped ability pipeline.</summary>
        public bool TryCast()
        {
            this.ResolveAbility();
            return this.ability != null && this.ability.TryActivate();
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            this.ResolveAbility();
            if (this.ability == null)
            {
                return;
            }

            var trigger = this.ability.Trigger;
            if (trigger != null)
            {
                if (context.Command.AbilityDown || (context.Command.AbilityHeld && !this.abilityHeld))
                {
                    trigger.Pull();
                }

                if (this.abilityHeld && !context.Command.AbilityHeld)
                {
                    trigger.Release();
                }
            }

            this.abilityHeld = context.Command.AbilityHeld;
            this.ability.Tick(context.DeltaTime);
        }

        [ContextMenu("Force Cast")]
        private void ForceCast()
        {
            this.ResolveAbility();
            this.ability?.TryActivate();
        }

        [ContextMenu("Reset Cooldown")]
        public void ResetCooldown()
        {
            this.ability?.CooldownCost?.ResetCooldown();
        }

        private void ResolveAbility()
        {
            if (this.ability != null)
            {
                return;
            }

            if (this.abilitiesRoot != null)
            {
                this.ability = this.abilitiesRoot.GetComponentInChildren<Ability>(true);
            }

            if (this.ability == null)
            {
                this.ability = this.GetComponentInChildren<Ability>(true);
            }

            if (this.ability == null)
            {
                this.ability = this.BootstrapSignaturePulse();
            }

            this.ability?.BindCaster(this);
        }

        private Ability BootstrapSignaturePulse()
        {
            if (this.abilitiesRoot == null)
            {
                var root = new GameObject("Abilities");
                root.transform.SetParent(this.transform, false);
                this.abilitiesRoot = root.transform;
            }

            var pulseTransform = this.abilitiesRoot.Find("SignaturePulse");
            GameObject pulseGo;
            if (pulseTransform == null)
            {
                pulseGo = new GameObject("SignaturePulse");
                pulseGo.transform.SetParent(this.abilitiesRoot, false);
            }
            else
            {
                pulseGo = pulseTransform.gameObject;
            }

            var ability = pulseGo.GetComponent<Ability>() ?? pulseGo.AddComponent<Ability>();
            if (pulseGo.GetComponent<PressTrigger>() == null)
            {
                pulseGo.AddComponent<PressTrigger>();
            }

            var cooldown = pulseGo.GetComponent<CooldownCost>() ?? pulseGo.AddComponent<CooldownCost>();
            cooldown.SetDuration(this.cooldownDuration);

            if (pulseGo.GetComponent<ManaCost>() == null)
            {
                pulseGo.AddComponent<ManaCost>();
            }

            var aim = pulseGo.GetComponent<SelfAim>() ?? pulseGo.AddComponent<SelfAim>();
            aim.HeightOffset = this.heightOffset;
            aim.Radius = this.radius;

            var resolver = pulseGo.GetComponent<SphereAoEResolver>() ?? pulseGo.AddComponent<SphereAoEResolver>();
            resolver.HitMask = this.hitMask;
            resolver.SkipSelf = true;

            if (pulseGo.GetComponent<InstantDelivery>() == null)
            {
                pulseGo.AddComponent<InstantDelivery>();
            }

            var damageEffect = pulseGo.GetComponent<DamageEffect>() ?? pulseGo.AddComponent<DamageEffect>();
            damageEffect.Damage = this.damage;

            var feedback = pulseGo.GetComponent<PulseFeedbackEffect>() ?? pulseGo.AddComponent<PulseFeedbackEffect>();
            feedback.PulseColor = this.pulseColor;
            feedback.PulseFeedbackDuration = this.pulseFeedbackDuration;

            ability.AutoBindFromSiblings();
            return ability;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            this.cooldownDuration = Mathf.Max(0f, this.cooldownDuration);
            this.damage = Mathf.Max(0f, this.damage);
            this.radius = Mathf.Max(0f, this.radius);
            this.pulseFeedbackDuration = Mathf.Max(0.05f, this.pulseFeedbackDuration);
        }
#endif
    }
}

