using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Face Player",
        description: "Turns the entity to face its current player target, waiting out turnaround.",
        story: "[Self] faces player",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0003")]
    public sealed partial class FacePlayerAction : Action
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        protected override Status OnStart()
        {
            var self = this.Self != null ? this.Self.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            if (self == null)
            {
                return Status.Failure;
            }

            var bridge = self.GetComponent<AICommandBridge>();
            var sensor = self.GetComponent<PlayerTargetSensor>();
            if (bridge == null || sensor == null || sensor.PlayerTarget == null)
            {
                return Status.Failure;
            }

            bridge.FaceTarget(sensor.PlayerTarget);
            return bridge.IsTurning ? Status.Running : Status.Success;
        }

        protected override Status OnUpdate()
        {
            var self = this.Self != null ? this.Self.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            if (self == null)
            {
                return Status.Failure;
            }

            var bridge = self.GetComponent<AICommandBridge>();
            var sensor = self.GetComponent<PlayerTargetSensor>();
            if (bridge == null || sensor == null || sensor.PlayerTarget == null)
            {
                return Status.Failure;
            }

            bridge.FaceTarget(sensor.PlayerTarget);
            return bridge.IsTurning ? Status.Running : Status.Success;
        }
    }
}
