using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Converts between the old effect payloads and <see cref="EffectPayload"/>
    /// so Domain callers can use the new types while Content and Presentation
    /// stay on the old path.
    /// </summary>
    public static class EffectPayloadAdapter
    {
        public static EffectPayload FromSituation(EffectSituation situation)
        {
            return new EffectPayload(
                situation.Host,
                FromUntypedSource(situation.Source),
                ResolveOriginator(situation),
                magnitude: 1f,
                deltaTime: 0f);
        }

        public static EffectSituation ToSituation(EffectPayload payload)
        {
            return new EffectSituation(ResolveHost(payload.Subject), ResolveSourceObject(payload));
        }

        public static EffectPayload FromCondition(
            ConditionPayload payload,
            ICondition condition,
            GameObject originator)
        {
            var source = condition != null
                ? EffectSource.FromCondition(condition)
                : EffectSource.None;
            return new EffectPayload(
                EffectHosts.ForObject(payload.Subject),
                source,
                originator,
                magnitude: 1f,
                deltaTime: payload.DeltaTime);
        }

        public static EffectSource FromUntypedSource(object source)
        {
            switch (source)
            {
                case IBoon boon:
                    return EffectSource.FromBoon(boon);
                case Ability ability:
                    return EffectSource.FromAbility(ability);
                case IAbilityCast cast:
                    return EffectSource.FromAbility(cast);
                case IEquippedWeapon weapon:
                    return EffectSource.FromWeapon(weapon);
                case ICondition condition:
                    return EffectSource.FromCondition(condition);
                default:
                    return EffectSource.None;
            }
        }

        public static IEffectHost ResolveHost(object subject)
        {
            if (subject == null)
            {
                return null;
            }

            if (subject is IEffectHost host)
            {
                return host;
            }

            return EffectHosts.ForObject(subject);
        }

        public static object ResolveSourceObject(EffectPayload payload)
        {
            if (payload.Source.HasValue)
            {
                return payload.Source.Value;
            }

            return payload.Originator;
        }

        public static GameObject ResolveOriginator(EffectSituation situation)
        {
            if (situation.Source is GameObject gameObject)
            {
                return gameObject;
            }

            if (situation.Source is Condition condition)
            {
                return condition.Source;
            }

            if (situation.Host?.HostComponent is Component component)
            {
                return component.gameObject;
            }

            return null;
        }
    }
}
