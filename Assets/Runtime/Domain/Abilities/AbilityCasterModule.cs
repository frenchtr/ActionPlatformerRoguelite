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
    public class AbilityCasterModule : CharacterModule, IHasAbilityCooldown, IHasAbilityCharges, IHasAbilityStage, IHasEquippedAbility, IAbilityLoadout, IDamageSource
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
        private bool initialized;
        private float baselineCooldownDuration = -1f;
        private PlayerStatGraphBehaviour playerStats;
        private IStat damageStat;
        private IStat radiusStat;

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

        public IAbilityCooldown AbilityCooldown => this.ability?.Cooldown;

        public IAbilityCharges AbilityCharges => this.ability?.Charges;

        public IAbilityCooldown Cooldown => this.AbilityCooldown;

        public float CooldownDuration =>
            this.ability?.Cooldown?.Duration ?? this.cooldownDuration;

        /// <summary>HUD stage id for staged abilities such as Shadowstep; zero when unstaged.</summary>
        public int AbilityStage
        {
            get
            {
                var stageCost = this.ability != null ? this.ability.GetComponent<ShadowstepStageCost>() : null;
                return stageCost != null ? stageCost.StageIndex : 0;
            }
        }

        public bool IsEvolved => this.isEvolved;

        public IStat Damage
        {
            get
            {
                this.Initialize();
                return this.damageStat;
            }
        }

        public IStat Radius
        {
            get
            {
                this.Initialize();
                return this.radiusStat;
            }
        }

        private void Awake()
        {
            this.Initialize();
        }

        /// <summary>
        /// Idempotent setup. Awake calls it in play mode; EditMode tests and tools call it directly.
        /// </summary>
        internal void Initialize()
        {
            if (this.initialized)
            {
                return;
            }

            this.initialized = true;
            var existingGraph = this.GetComponent<PlayerStatGraphBehaviour>();
            this.playerStats = PlayerStatGraphBehaviour.ResolveOrAdd(this.gameObject);
            if (existingGraph == null && this.playerStats != null)
            {
                this.playerStats.ApplyCharacterBases(this.damage, this.radius);
            }

            this.damageStat = this.playerStats != null ? this.playerStats.AbilityPowerView : null;
            this.radiusStat = this.playerStats != null ? this.playerStats.AbilityRadiusView : null;
            if (this.damageStat != null)
            {
                this.damageStat.Changed += this.OnAbilityTuningStatChanged;
            }

            if (this.radiusStat != null)
            {
                this.radiusStat.Changed += this.OnAbilityTuningStatChanged;
            }
            this.ResolveAbility();
            this.CaptureBaselineCooldown();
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
            this.ability?.ReduceCost(amount);
        }

        public float GetAbilityCostAmount()
        {
            this.ResolveAbility();
            return this.ability != null ? this.ability.GetCostAmount() : 0f;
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
            this.ability?.SetCooldownDuration(this.cooldownDuration);
        }

        public void Reset()
        {
            this.CaptureBaselineCooldown();
            this.isEvolved = false;
            this.cooldownDuration = Mathf.Max(0f, this.baselineCooldownDuration);
            this.ability?.ResetCosts();
            if (this.playerStats != null)
            {
                this.playerStats.Graph.AbilityPowerStat.ClearModifiers();
                this.playerStats.Graph.SetAbilityPowerBase(this.damage);
                this.playerStats.Graph.AbilityRadiusStat.ClearModifiers();
                this.playerStats.Graph.SetAbilityRadiusBase(this.radius);
            }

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
            if (damageEffect != null && this.damageStat != null && damageEffect.UseCasterDamage)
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

            this.PushAbilityTuningToAbility();
            this.SignalBus?.Publish(new AbilityCooldownChangedSignal
            {
                Target = this,
                Remaining = this.AbilityCooldown != null ? this.AbilityCooldown.Remaining : 0f,
                Duration = this.CooldownDuration,
                IsReady = this.AbilityCooldown == null || this.AbilityCooldown.IsReady,
            });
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
            this.PushAbilityTuningToAbility();
        }

        /// <summary>Attempts to activate the equipped ability pipeline.</summary>
        public bool TryCast()
        {
            this.ResolveAbility();
            return this.ability != null && this.ability.TryCast();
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
            this.ability.Context.MoveInput = context.Command.MoveX;
            this.ability.Tick(context.DeltaTime);
        }

        [ContextMenu("Force Cast")]
        private void ForceCast()
        {
            this.ResolveAbility();
            this.ability?.TryCast();
        }

        [ContextMenu("Reset Cooldown")]
        public void ResetCooldown()
        {
            this.ability?.ResetCooldown();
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

