using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Effects
{
    /// <summary>
    /// Converts between the new <see cref="EffectPayload"/> and the old
    /// <see cref="EffectSituation"/> while Domain effects still consume the old path.
    /// Rank stays on the old situation until the contract step.
    /// </summary>
    public static class EffectPayloadSituations
    {
        public static EffectPayload ForBoon(IRunHost host, IBoon boon, float magnitude = 1f)
        {
            var effectHost = EffectHosts.ForRunHost(host);
            return new EffectPayload(
                effectHost,
                EffectSource.FromBoon(boon),
                OriginatorOf(effectHost),
                magnitude);
        }

        public static EffectPayload FromSituation(EffectSituation situation)
        {
            return new EffectPayload(
                situation.Host,
                WrapSource(situation.Source),
                OriginatorOf(situation.Host, situation.Source));
        }

        public static EffectSituation ToSituation(EffectPayload payload, EffectRank rank = default)
        {
            return new EffectSituation(HostOf(payload.Subject), SourceOf(payload.Source), rank);
        }

        public static EffectSource WrapSource(object source)
        {
            switch (source)
            {
                case null:
                    return EffectSource.None;
                case EffectSource marker:
                    return marker;
                case IBoon boon:
                    return EffectSource.FromBoon(boon);
                case Ability ability:
                    return EffectSource.FromAbility(ability);
                case IAbilityCast abilityCast:
                    return EffectSource.FromAbility(abilityCast);
                case IEquippedWeapon weapon:
                    return EffectSource.FromWeapon(weapon);
                case ICondition condition:
                    return EffectSource.FromCondition(condition);
                default:
                    return EffectSource.None;
            }
        }

        private static IEffectHost HostOf(object subject)
        {
            switch (subject)
            {
                case null:
                    return null;
                case IEffectHost host:
                    return host;
                case IRunHost runHost:
                    return EffectHosts.ForRunHost(runHost);
                case IHealth health:
                    return EffectHosts.ForHealth(health);
                default:
                    return EffectHosts.ForObject(subject);
            }
        }

        private static object SourceOf(EffectSource source)
        {
            return source.HasValue ? source.Value : null;
        }

        private static GameObject OriginatorOf(IEffectHost host, object source = null)
        {
            if (host?.HostComponent != null)
            {
                return host.HostComponent.gameObject;
            }

            return source as GameObject;
        }
    }
}
