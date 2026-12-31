using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Character sim bridge: maps AbilityDown/Held to trigger Pull/Release, ticks the active ability,
    /// and exposes <see cref="IAbilityLoadout"/> / <see cref="IHasAbilityCooldown"/> for offerings and HUD.
    /// </summary>
    public class AbilityCasterModule : CharacterModule, IHasAbilityCooldown, IHasAbilityCharges, IAbilityLoadout, IDamageSource
    {
        /// <summary>
        /// Full cooldown investment (Quickcast, Haste, Deep Focus, Spell Echo) lands here.
        /// </summary>
        public const float MinimumCooldownDuration = 1.35f;

        [Header("Ability")]
        [SerializeField]
        private Ability ability;

        [SerializeField]
        private Transform abilitiesRoot;

        [Header("Cooldown defaults")]
        [SerializeField]
        private float cooldownDuration = 3.5f;

        [Header("Pulse defaults (used when bootstrapping SignaturePulse)")]
        [SerializeField]
        private float damage = 22f;

        [SerializeField]
        private float radius = 2.2f;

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
        private float authoredCooldownDuration = -1f;
        private float baselineManaCost = -1f;
        private float baselineHealthCost = -1f;
        private bool baselinesCostCaptured;
        private Stat damageStat;
        private Stat radiusStat;

        public override int Priority => 35;

        public ISignalBus SignalBus => this.signalBus;

        public Ability ActiveAbility => this.ability;

        public Transform AbilitiesRoot
        {
            get
            {
                this.EnsureAbilitiesRoot();
                return this.abilitiesRoot;
            }
        }

        public string EquippedAbilityId
        {
            get
            {
                if (this.ability == null)
                {
                    return string.Empty;
                }

                var identity = this.ability.GetComponent<SignatureAbilityIdentity>();
                return identity != null ? identity.Id ?? string.Empty : string.Empty;
            }
        }

        /// <summary>Cooldown timer for the equipped ability (smoke scripts / debug).</summary>
        public IAbilityCooldown Ability => this.AbilityCooldown;

        public IAbilityCooldown AbilityCooldown => this.ability?.CooldownCost;

        public IAbilityCharges AbilityCharges => this.ability?.ChargeCost;

        public IAbilityCooldown Cooldown => this.AbilityCooldown;

        public float CooldownDuration =>
            this.ability?.CooldownCost?.Duration ?? this.cooldownDuration;

        public bool IsEvolved => this.isEvolved;

        public IStat Damage => this.damageStat;

        public IStat Radius => this.radiusStat;

        private void Awake()
        {
            this.damageStat = new Stat { Base = this.damage };
            this.radiusStat = new Stat { Base = this.radius };
            this.damageStat.Changed += this.OnAbilityTuningStatChanged;
            this.radiusStat.Changed += this.OnAbilityTuningStatChanged;
            this.ResolveAbility();
            this.CaptureBaselineCooldown();
            this.CaptureAuthoredCooldown();
            this.CaptureBaselineCosts();
            this.ability?.BindCaster(this);
            this.PushAbilityTuningToAbility();
        }

        private void OnDestroy()
        {
            if (this.damageStat != null)
            {
                this.damageStat.Changed -= this.OnAbilityTuningStatChanged;
            }

            if (this.radiusStat != null)
            {
                this.radiusStat.Changed -= this.OnAbilityTuningStatChanged;
            }
        }

        public const float MinimumCost = 1f;

        public void ReduceCost(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            this.ResolveAbility();
            this.CaptureBaselineCosts();

            var manaCost = this.ability?.ManaCost;
            if (manaCost != null && manaCost.enabled)
            {
                if (manaCost.Amount > MinimumCost)
                {
                    manaCost.Amount = Mathf.Max(MinimumCost, manaCost.Amount - amount);
                }

                return;
            }

            var healthCost = this.ability?.HealthCost;
            if (healthCost != null && healthCost.enabled && healthCost.Amount > MinimumCost)
            {
                healthCost.Amount = Mathf.Max(MinimumCost, healthCost.Amount - amount);
            }
        }

        public float GetAbilityCostAmount()
        {
            this.ResolveAbility();
            var manaCost = this.ability?.ManaCost;
            if (manaCost != null && manaCost.enabled)
            {
                return manaCost.Amount;
            }

            var healthCost = this.ability?.HealthCost;
            if (healthCost != null && healthCost.enabled)
            {
                return healthCost.Amount;
            }

            return 0f;
        }

        public void Evolve(float cooldownReduction)
        {
            // Cooldown lives on the evolution's Effect. This call only latches the form.
            this.isEvolved = true;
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
            this.CaptureBaselineCosts();
            this.isEvolved = false;
            this.cooldownDuration = Mathf.Max(0f, this.baselineCooldownDuration);
            this.RestoreAuthoredCooldown();
            this.ability?.CooldownCost?.ResetCooldown();
            if (this.damageStat != null)
            {
                this.damageStat.ClearModifiers();
                this.damageStat.Base = this.damage;
            }

            if (this.radiusStat != null)
            {
                this.radiusStat.ClearModifiers();
                this.radiusStat.Base = this.radius;
            }

            this.RestoreBaselineCosts();
            this.PushAbilityTuningToAbility();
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

        private void CaptureAuthoredCooldown()
        {
            if (this.ability?.CooldownCost == null)
            {
                this.authoredCooldownDuration = -1f;
                return;
            }

            this.authoredCooldownDuration = this.ability.CooldownCost.Duration;
        }

        private void RestoreAuthoredCooldown()
        {
            if (this.ability?.CooldownCost == null)
            {
                return;
            }

            var restore = this.authoredCooldownDuration >= 0f
                ? this.authoredCooldownDuration
                : this.cooldownDuration;
            this.ability.CooldownCost.SetDuration(restore);
        }

        private void CaptureBaselineCosts()
        {
            if (this.baselinesCostCaptured)
            {
                return;
            }

            this.ResolveAbility();
            if (this.ability == null)
            {
                return;
            }

            if (this.ability.ManaCost != null)
            {
                this.baselineManaCost = this.ability.ManaCost.Amount;
            }

            if (this.ability.HealthCost != null)
            {
                this.baselineHealthCost = this.ability.HealthCost.Amount;
            }

            this.baselinesCostCaptured = true;
        }

        private void RestoreBaselineCosts()
        {
            if (!this.baselinesCostCaptured || this.ability == null)
            {
                return;
            }

            if (this.ability.ManaCost != null && this.baselineManaCost >= 0f)
            {
                this.ability.ManaCost.Amount = this.baselineManaCost;
            }

            if (this.ability.HealthCost != null && this.baselineHealthCost >= 0f)
            {
                this.ability.HealthCost.Amount = this.baselineHealthCost;
            }
        }

        private void OnAbilityTuningStatChanged()
        {
            this.PushAbilityTuningToAbility();
        }

        private void PushAbilityTuningToAbility()
        {
            this.ResolveAbility();
            if (this.ability == null)
            {
                return;
            }

            var abilityRoot = this.ability.gameObject;
            var damageEffect = abilityRoot.GetComponent<DamageEffect>()
                ?? abilityRoot.GetComponentInChildren<DamageEffect>(true);
            if (damageEffect != null && this.damageStat != null)
            {
                damageEffect.Damage = this.damageStat.Value;
            }

            if (this.radiusStat != null)
            {
                var selfAim = abilityRoot.GetComponent<SelfAim>()
                    ?? abilityRoot.GetComponentInChildren<SelfAim>(true);
                if (selfAim != null)
                {
                    selfAim.Radius = this.radiusStat.Value;
                }

                var forwardBox = abilityRoot.GetComponent<ForwardBoxResolver>()
                    ?? abilityRoot.GetComponentInChildren<ForwardBoxResolver>(true);
                if (forwardBox != null)
                {
                    forwardBox.ForwardOffset = this.radiusStat.Value;
                }
            }
        }

        /// <summary>
        /// Makes <paramref name="next"/> the ability the Ability button casts, and drops the previous pipeline.
        /// Keeps the adopted Ability's authored cooldown or charges, then pushes damage and radius.
        /// </summary>
        public void AdoptAbility(Ability next)
        {
            if (next == null)
            {
                return;
            }

            var previous = this.ability;
            this.ability = next;
            next.BindCaster(this);
            if (previous != null && previous != next)
            {
                DestroyObject(previous.gameObject);
            }

            this.CaptureAuthoredCooldown();
            this.PushAbilityTuningToAbility();
        }

        /// <summary>
        /// Builds the signature pulse when the catalog has no prefab for it, or the caster has something else equipped.
        /// </summary>
        public void EnsureSignaturePulse()
        {
            if (this.ability != null
                && string.Equals(this.EquippedAbilityId, SignatureAbilityIds.Pulse, System.StringComparison.Ordinal))
            {
                return;
            }

            var previous = this.ability;
            this.ability = null;
            if (previous != null)
            {
                DestroyObject(previous.gameObject);
            }

            this.ability = this.BootstrapSignaturePulse();
            this.ability.BindCaster(this);
            this.ability.CooldownCost?.SetDuration(this.cooldownDuration);
            this.CaptureAuthoredCooldown();
            this.PushAbilityTuningToAbility();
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
            if (this.authoredCooldownDuration < 0f)
            {
                this.CaptureAuthoredCooldown();
            }
        }

        private void EnsureAbilitiesRoot()
        {
            if (this.abilitiesRoot != null)
            {
                return;
            }

            var root = new GameObject("Abilities");
            root.transform.SetParent(this.transform, false);
            this.abilitiesRoot = root.transform;
        }

        private static void DestroyObject(GameObject target)
        {
            if (target == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private Ability BootstrapSignaturePulse()
        {
            this.EnsureAbilitiesRoot();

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
            damageEffect.Damage = this.damageStat != null ? this.damageStat.Value : this.damage;

            var feedback = pulseGo.GetComponent<PulseFeedbackEffect>() ?? pulseGo.AddComponent<PulseFeedbackEffect>();
            feedback.PulseColor = this.pulseColor;
            feedback.PulseFeedbackDuration = this.pulseFeedbackDuration;

            ability.AutoBindFromSiblings();
            var identity = pulseGo.GetComponent<SignatureAbilityIdentity>()
                ?? pulseGo.AddComponent<SignatureAbilityIdentity>();
            identity.Assign(SignatureAbilityIds.Pulse);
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

