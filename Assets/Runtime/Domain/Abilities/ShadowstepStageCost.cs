using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Stage state for Shadowstep.
    /// Stage 1 (cloak) spends a charge and no mana. Activating Stage 1 applies the
    /// Invisibility Condition to the player. Breaking the cloak for any reason
    /// removes that Condition. While cloaked, Stage 2 (strike) spends mana and no
    /// charge. Taking damage or landing a hit breaks the cloak and returns to Stage 1.
    /// </summary>
    public sealed class ShadowstepStageCost : MonoBehaviour, IAbilityCondition, IAbilityCost, IAbilityTickable
    {
        [SerializeField]
        private float damageBreakEpsilon = 0.001f;

        [SerializeField]
        private ConditionTemplate invisibilityTemplate;

        private IHasAbilityCooldown entity;
        private ISignalBus signalBus;
        private bool cloaked;
        private float cloakedHealth;
        private bool subscribed;
        private bool castCostSnapshotValid;
        private bool strikeCast;

        public bool IsCloaked => this.cloaked;

        /// <summary>
        /// True when the current cast is Stage 2. Captured from cloak state at the
        /// first cost query so later Stage 1 cloak cannot change the spend.
        /// </summary>
        internal bool IsStrikeCast
        {
            get
            {
                this.EnsureCastCostSnapshot();
                return this.strikeCast;
            }
        }

        public ConditionTemplate InvisibilityTemplate
        {
            get => this.invisibilityTemplate;
            set => this.invisibilityTemplate = value;
        }

        public ShadowstepCastStage CastStage { get; private set; } = ShadowstepCastStage.None;

        /// <summary>HUD stage id: 2 while the player is cloaked and Stage 2 strike is ready, else 1.</summary>
        public int StageIndex => this.cloaked ? ShadowstepStages.Strike : ShadowstepStages.Cloak;

        public void Bind(IHasAbilityCooldown target, ISignalBus bus)
        {
            this.UnsubscribeDamage();
            this.entity = target;
            this.signalBus = bus;
            this.SubscribeDamage();
        }

        public bool Evaluate(AbilityContext context)
        {
            return true;
        }

        public void Commit(AbilityContext context)
        {
            this.EnsureCastCostSnapshot();
            if (this.cloaked)
            {
                this.CastStage = ShadowstepCastStage.Strike;
            }
            else
            {
                this.CastStage = ShadowstepCastStage.Cloak;
                this.cloaked = true;
                this.CaptureHealth();
                this.ApplyInvisibility(context);
            }

            this.PublishCast();
        }

        public void Tick(float deltaTime)
        {
            if (this.cloaked && this.HasTakenDamage())
            {
                this.BreakCloak();
            }
        }

        /// <summary>
        /// Ends the cloak and returns to Stage 1.
        /// Does nothing when the player is not cloaked.
        /// </summary>
        public void BreakCloak()
        {
            if (!this.cloaked)
            {
                return;
            }

            this.ClearCloak();
        }

        /// <summary>
        /// Restores the cloak without spending a charge. Used when a Boon keeps the player unseen.
        /// </summary>
        public void Recloak()
        {
            if (this.cloaked)
            {
                this.CastStage = ShadowstepCastStage.Strike;
                return;
            }

            this.cloaked = true;
            this.CastStage = ShadowstepCastStage.Strike;
            this.CaptureHealth();
            this.ApplyInvisibility(null);
            this.PublishCast();
        }

        public bool KeepsCloakOnHit()
        {
            var rules = this.GetComponent<BoonRulesBehaviour>()
                ?? this.GetComponentInParent<BoonRulesBehaviour>();
            return rules != null && rules.Has(BoonRuleId.QuietBlade);
        }

        private void OnDestroy()
        {
            this.UnsubscribeDamage();
            this.ClearCloak();
        }

        /// <summary>
        /// Drops the Stage 1/2 spend snapshot after the cast finishes or the cloak breaks.
        /// </summary>
        internal void ClearCastCostSnapshot()
        {
            this.castCostSnapshotValid = false;
        }

        private void EnsureCastCostSnapshot()
        {
            if (this.castCostSnapshotValid)
            {
                return;
            }

            this.strikeCast = this.cloaked;
            this.castCostSnapshotValid = true;
        }

        private void ClearCloak()
        {
            this.cloaked = false;
            this.CastStage = ShadowstepCastStage.None;
            this.ClearCastCostSnapshot();
            this.RemoveInvisibility();
        }

        private void ApplyInvisibility(AbilityContext context)
        {
            var bank = this.ResolveConditionBank(context);
            if (bank == null || this.invisibilityTemplate == null)
            {
                return;
            }

            if (bank.CountByTemplateId(this.invisibilityTemplate.Id) > 0)
            {
                return;
            }

            bank.Apply(this.invisibilityTemplate, this.ResolveSource(context));
        }

        private void RemoveInvisibility()
        {
            var bank = this.ResolveConditionBank(null);
            if (bank == null)
            {
                return;
            }

            var templateId = this.invisibilityTemplate != null
                ? this.invisibilityTemplate.Id
                : InvisibilityIds.TemplateId;
            for (var i = bank.Conditions.Count - 1; i >= 0; i--)
            {
                var condition = bank.Conditions[i];
                if (condition != null && condition.TemplateId == templateId)
                {
                    bank.Remove(condition);
                }
            }
        }

        private IConditionBank ResolveConditionBank(AbilityContext context)
        {
            var owner = context?.Owner;
            if (owner != null)
            {
                var fromOwner = owner.GetComponent<ConditionBank>()
                    ?? owner.GetComponentInParent<ConditionBank>()
                    ?? owner.GetComponentInChildren<ConditionBank>(true);
                if (fromOwner != null)
                {
                    return fromOwner;
                }
            }

            if (this.entity is Component component)
            {
                var fromEntity = component.GetComponentInParent<ConditionBank>()
                    ?? component.GetComponentInChildren<ConditionBank>(true);
                if (fromEntity != null)
                {
                    return fromEntity;
                }
            }

            return this.GetComponentInParent<ConditionBank>()
                ?? this.GetComponentInChildren<ConditionBank>(true);
        }

        private GameObject ResolveSource(AbilityContext context)
        {
            if (context?.Owner != null)
            {
                return context.Owner;
            }

            if (this.entity is Component component)
            {
                return component.gameObject;
            }

            return this.gameObject;
        }

        private void SubscribeDamage()
        {
            if (this.subscribed || this.signalBus == null)
            {
                return;
            }

            this.signalBus.Subscribe<DamagedSignal>(this.OnDamaged);
            this.subscribed = true;
        }

        private void UnsubscribeDamage()
        {
            if (!this.subscribed || this.signalBus == null)
            {
                this.subscribed = false;
                return;
            }

            this.signalBus.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.subscribed = false;
        }

        private void OnDamaged(DamagedSignal signal)
        {
            if (!this.cloaked || signal.Amount <= 0f || !this.IsOwnHit(signal) || this.KeepsCloakOnHit())
            {
                return;
            }

            this.BreakCloak();
        }

        /// <summary>
        /// A hit is damage the owner dealt to someone else. A swing that misses is not a hit.
        /// </summary>
        private bool IsOwnHit(DamagedSignal signal)
        {
            var owner = this.ResolveOwnerRoot();
            if (owner == null || signal.Source is not Component source)
            {
                return false;
            }

            if (signal.Target is Component target && target.transform.root == owner)
            {
                return false;
            }

            return source.transform.root == owner;
        }

        private Transform ResolveOwnerRoot()
        {
            if (this.entity is Component component)
            {
                return component.transform.root;
            }

            return this.transform.root;
        }

        private void CaptureHealth()
        {
            var health = this.ResolveOwnerHealth();
            this.cloakedHealth = health != null && health.Health != null
                ? health.Health.Current.Value
                : 0f;
        }

        private bool HasTakenDamage()
        {
            var health = this.ResolveOwnerHealth();
            if (health == null || health.Health == null)
            {
                return false;
            }

            return health.Health.Current.Value < this.cloakedHealth - Mathf.Max(0f, this.damageBreakEpsilon);
        }

        private IHasHealth ResolveOwnerHealth()
        {
            if (this.entity is Component component)
            {
                var fromEntity = component.GetComponentInParent<IHasHealth>()
                    ?? component.GetComponentInChildren<IHasHealth>(true);
                if (fromEntity != null)
                {
                    return fromEntity;
                }
            }

            return this.GetComponentInParent<IHasHealth>()
                ?? this.GetComponentInChildren<IHasHealth>(true);
        }

        private void PublishCast()
        {
            if (this.entity == null)
            {
                return;
            }

            this.signalBus?.Publish(new AbilityCastSignal { Target = this.entity });
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            this.damageBreakEpsilon = Mathf.Max(0f, this.damageBreakEpsilon);
        }
#endif
    }
}
