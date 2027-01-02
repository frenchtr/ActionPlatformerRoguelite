using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.MeleeDefense;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Weapon hit: riposte multiplier, then a backstab when the swing lands from behind.
    /// Exclusions and presentation stay with the delivery and <see cref="SwingFeedback"/>.
    /// </summary>
    public sealed class SwingDamageEffect : MonoBehaviour, IAbilityEffect
    {
        [SerializeField]
        private float damage = 14f;

        [SerializeField]
        private float riposteDamageMultiplier = RiposteDamage.DefaultMultiplier;

        [SerializeField]
        [Tooltip("Damage type asset. Empty uses DamageType.None.")]
        private DamageType damageType;

        public float Damage
        {
            get => this.damage;
            set => this.damage = Mathf.Max(0f, value);
        }

        public float RiposteMultiplier
        {
            get => this.riposteDamageMultiplier;
            set => this.riposteDamageMultiplier = Mathf.Max(0f, value);
        }

        public IDamageType Type
        {
            get => this.damageType != null ? this.damageType : DamageType.None;
            set => this.damageType = value as DamageType;
        }

        /// <summary>
        /// Added on top of <see cref="Damage"/> for one heavy cast. Zero on a light swing.
        /// </summary>
        public float HeavyDamageBonus { get; set; }

        /// <summary>True while the next weapon swing carries a Grapple arrival bonus.</summary>
        public bool GrappleStrikeArmed => this.grappleDamageMultiplier > 1f || this.grappleStunDuration > 0f;

        private float grappleDamageMultiplier = 1f;
        private float grappleStunDuration;
        private ConditionTemplate grappleStunned;

        /// <summary>
        /// Doubles the next connecting swing damage and stuns each target it hits.
        /// The bonus is spent when the swing applies.
        /// </summary>
        public void ArmGrappleStrike(
            float damageMultiplier,
            float stunDuration,
            ConditionTemplate stunned)
        {
            this.grappleDamageMultiplier = Mathf.Max(1f, damageMultiplier);
            this.grappleStunDuration = Mathf.Max(0f, stunDuration);
            this.grappleStunned = stunned;
        }

        public void ClearGrappleStrike()
        {
            this.grappleDamageMultiplier = 1f;
            this.grappleStunDuration = 0f;
            this.grappleStunned = null;
        }

        public void Apply(AbilityContext context)
        {
            if (context?.Targets == null || context.Owner == null)
            {
                return;
            }

            var source = context.Owner.GetComponent<WeaponModule>()
                ?? context.Owner.GetComponentInParent<WeaponModule>();
            if (source == null)
            {
                return;
            }

            var feedback = this.GetComponent<SwingFeedback>();
            var grappleMultiplier = this.grappleDamageMultiplier;
            var grappleStun = this.grappleStunDuration;
            var grappleStunnedTemplate = this.grappleStunned;
            for (var i = 0; i < context.Targets.Count; i++)
            {
                var target = context.Targets[i];
                if (target?.Health == null)
                {
                    continue;
                }

                var riposteTarget = FindRiposte(target);
                var amount = RiposteDamage.Resolve(
                    Mathf.Max(0f, this.damage + this.HeavyDamageBonus),
                    this.riposteDamageMultiplier,
                    riposteTarget,
                    out var wasRiposte);
                amount = BackstabDamage.Resolve(source, target, amount);
                var rules = source.GetComponent<BoonRulesBehaviour>();
                if (rules != null)
                {
                    amount = rules.ModifyWeaponHit(new WeaponHitQuery
                    {
                        Damage = amount,
                        BodiesHit = context.Targets.Count,
                        IsBehind = BackstabDamage.HitsBehind(source, target),
                        IsRiposte = wasRiposte,
                        FromGrappleStrike = grappleMultiplier > 1f || grappleStun > 0f,
                        Target = target,
                    });
                }

                amount *= grappleMultiplier;
                target.Health.TakeDamage(source, amount, this.Type);
                if (grappleStun > 0f && target is Component targetComponent)
                {
                    StunEffect.Apply(
                        targetComponent.gameObject,
                        grappleStunnedTemplate,
                        source,
                        context.Owner,
                        grappleStun);
                }

                feedback?.OnHit(wasRiposte);
            }

            this.ClearGrappleStrike();
        }

        private static IRiposteVulnerable FindRiposte(IHasHealth target)
        {
            if (target is not Component component)
            {
                return null;
            }

            return component.GetComponent<IRiposteVulnerable>()
                ?? component.GetComponentInParent<IRiposteVulnerable>();
        }
    }
}
