using TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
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
