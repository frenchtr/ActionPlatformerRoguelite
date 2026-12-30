using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.RunEconomy;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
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
