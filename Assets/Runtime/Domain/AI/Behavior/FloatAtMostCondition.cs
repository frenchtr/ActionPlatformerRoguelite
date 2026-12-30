using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "AI Float At Most",
        category: "Conditions/AI",
        story: "[Value] is at most [Threshold]",
        id: "c10a4100a1f04c9a8b1e2d3f4a5c0006")]
    public sealed partial class FloatAtMostCondition : Condition
    {
        [SerializeReference]
        public BlackboardVariable<float> Value;

        [SerializeReference]
        public BlackboardVariable<float> Threshold;

        public override bool IsTrue()
        {
            if (this.Value == null || this.Threshold == null)
            {
                return false;
            }

            return this.Value.Value <= this.Threshold.Value;
        }
    }
}
