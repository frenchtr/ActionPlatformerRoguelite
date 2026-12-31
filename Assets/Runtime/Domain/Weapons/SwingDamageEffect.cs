using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat;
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

        /// <summary>
        /// Added on top of <see cref="Damage"/> for one heavy cast. Zero on a light swing.
        /// </summary>
        public float HeavyDamageBonus { get; set; }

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
                        Target = target,
                    });
                }

                amount = TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities.PrototypeAbilityRuntime.ModifyNextPlayerAttack(source.gameObject, amount);
                target.Health.TakeDamage(source, amount, null);
                feedback?.OnHit(wasRiposte);
            }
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
