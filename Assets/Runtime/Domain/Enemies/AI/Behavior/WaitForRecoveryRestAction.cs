using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Recovery Rest",
        description: "Waits for the specified recovery rest duration before starting the next move.",
        story: "Rest for [Duration] seconds",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0004")]
    public sealed partial class WaitForRecoveryRestAction : Action
    {
        [SerializeReference]
        public BlackboardVariable<float> Duration;

        private float remaining;

        protected override Status OnStart()
        {
            var duration = this.Duration != null ? this.Duration.Value : 0.5f;
            if (duration <= 0f)
            {
                return Status.Success;
            }

            this.remaining = duration;
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            this.remaining -= UnityEngine.Time.deltaTime;
            return this.remaining <= 0f ? Status.Success : Status.Running;
        }
    }
}
