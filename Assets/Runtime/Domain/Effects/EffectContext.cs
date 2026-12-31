using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Shared arguments for atomic <see cref="IEffect"/> commands.
    /// </summary>
    public readonly struct EffectContext
    {
        public GameObject Source { get; init; }

        public IConditionBank Target { get; init; }

        public float DeltaTime { get; init; }

        public ICondition Condition { get; init; }
    }
}
