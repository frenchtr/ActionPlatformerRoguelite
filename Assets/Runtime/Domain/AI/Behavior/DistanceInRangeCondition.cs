using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "AI Distance In Range",
        category: "Conditions/AI",
        story: "[Distance] is between [MinDistance] and [MaxDistance]",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0012")]
    public sealed partial class DistanceInRangeCondition : Condition
    {
        [SerializeReference]
        public BlackboardVariable<float> Distance;

        [SerializeReference]
        public BlackboardVariable<float> MinDistance;

        [SerializeReference]
        public BlackboardVariable<float> MaxDistance;

        public override bool IsTrue()
        {
            if (this.Distance == null)
            {
                return false;
            }

            var value = this.Distance.Value;
            var min = this.MinDistance != null ? this.MinDistance.Value : 0f;
            var max = this.MaxDistance != null ? this.MaxDistance.Value : float.MaxValue;
            return value >= min && value <= max;
        }
    }
}
