using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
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
                    return Resolve<IHasHealth>(subject)?.Health?.Maximum;
                case EffectStatTarget.WeaponDamage:
                    return Resolve<IWeaponLoadout>(subject)?.Damage;
                default:
                    return null;
            }
        }

        public static IHealth ResolveHealth(object subject)
        {
            return Resolve<IHasHealth>(subject)?.Health;
        }

        public static T Resolve<T>(object subject) where T : class
        {
            if (subject is IOfferingHost host && host.TryGet<T>(out var fromHost))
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
