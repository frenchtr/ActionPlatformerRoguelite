using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    public static class EffectStatResolver
    {
        public static GameObject ResolveTargetObject(IConditionBank bank)
        {
            return bank is Component component ? component.gameObject : null;
        }

        public static IStat ResolveStat(object subject, EffectStatTarget target)
        {
            switch (target)
            {
                case EffectStatTarget.MoveSpeed:
                    return Resolve<IHasMoveSpeed>(subject)?.MoveSpeed;
                case EffectStatTarget.MaximumHealth:
                    return ResolveMaximum(subject);
                case EffectStatTarget.WeaponDamage:
                    return Resolve<IWeaponLoadout>(subject)?.Damage;
                case EffectStatTarget.MaximumMana:
                    return ResolveMaximumMana(subject);
                case EffectStatTarget.AbilityDamage:
                    return Resolve<IAbilityLoadout>(subject)?.Damage;
                case EffectStatTarget.AbilityRadius:
                    return Resolve<IAbilityLoadout>(subject)?.Radius;
                case EffectStatTarget.XpGainMultiplier:
                    return Resolve<IRunRewardScalars>(subject)?.XpGain;
                case EffectStatTarget.GoldGainMultiplier:
                    return Resolve<IRunRewardScalars>(subject)?.GoldGain;
                case EffectStatTarget.ShopPriceMultiplier:
                    return Resolve<IRunRewardScalars>(subject)?.ShopPrice;
                default:
                    return null;
            }
        }

        public static IMana ResolveMana(object subject)
        {
            if (subject is Mana.Mana mana)
            {
                return mana;
            }

            return Resolve<IHasMana>(subject)?.Mana;
        }

        public static IHealth ResolveHealth(object subject)
        {
            if (subject is Health.Health health)
            {
                return health;
            }

            return Resolve<IHasHealth>(subject)?.Health;
        }

        private static IStat ResolveMaximum(object subject)
        {
            if (subject is Health.Health health)
            {
                return health.Maximum;
            }

            return Resolve<IHasHealth>(subject)?.Health?.Maximum;
        }

        private static IStat ResolveMaximumMana(object subject)
        {
            if (subject is Mana.Mana mana)
            {
                return mana.Maximum;
            }

            return Resolve<IHasMana>(subject)?.Mana?.Maximum;
        }

        public static T Resolve<T>(object subject) where T : class
        {
            if (subject is IRunHost host && host.TryGet<T>(out var fromHost))
            {
                return fromHost;
            }

            if (subject is T direct)
            {
                return direct;
            }

            if (subject is Component component)
            {
                return component.GetComponent<T>();
            }

            return null;
        }
    }
}
