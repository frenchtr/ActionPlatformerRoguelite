using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    public interface ICondition : IEffectSource
    {
        IConditionTemplate Template { get; }

        object Source { get; }

        GameObject Originator { get; }

        float Magnitude { get; set; }

        /// <summary>
        /// Seconds left. The bank owns the lifecycle clock that writes this value.
        /// </summary>
        float Time { get; set; }

        void Apply(ConditionPayload payload);

        void Tick(ConditionPayload payload);

        /// <summary>
        /// Timer reached zero. The bank then calls <see cref="Remove"/>.
        /// </summary>
        void Expire(ConditionPayload payload);

        /// <summary>
        /// A game effect stripped this condition before it finished.
        /// The bank then calls <see cref="Remove"/>.
        /// </summary>
        void Dispel(ConditionPayload payload);

        /// <summary>
        /// Left the bank for any reason: expiry, dispel, or teardown.
        /// </summary>
        void Remove(ConditionPayload payload);
    }
}
