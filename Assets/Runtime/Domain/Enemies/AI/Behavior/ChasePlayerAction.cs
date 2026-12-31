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
        name: "AI Chase Player",
        description: "Chases the player until within StopDistance. Fails if target is lost or beyond MaxChaseDistance.",
        story: "[Self] chases player within [StopDistance] (abort beyond [MaxChaseDistance])",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0002")]
    public sealed partial class ChasePlayerAction : Action
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        [SerializeReference]
        public BlackboardVariable<float> StopDistance;

        [SerializeReference]
        public BlackboardVariable<float> MaxChaseDistance;

        [SerializeReference]
        public BlackboardVariable<float> TargetOffsetX;

        [SerializeReference]
        public BlackboardVariable<float> StandoffDistance;

        private ChaseBehaviour chase;
        private PlayerTargetSensor targetSensor;
        private bool started;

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

            this.chase = self.GetComponent<ChaseBehaviour>();
            this.targetSensor = self.GetComponent<PlayerTargetSensor>();
            if (this.chase == null)
            {
                return Status.Failure;
            }

            var stop = this.StopDistance != null && this.StopDistance.Value > 0f ? this.StopDistance.Value : 1.5f;
            var offsetX = this.TargetOffsetX != null ? this.TargetOffsetX.Value : 0f;
            var standoff = this.StandoffDistance != null ? this.StandoffDistance.Value : 0f;
            if (!this.chase.Begin(stop, offsetX, standoff))
            {
                return Status.Failure;
            }

            this.started = true;
            return this.EvaluateProgress();
        }

        protected override Status OnUpdate()
        {
            if (this.chase != null && this.TargetOffsetX != null)
            {
                this.chase.SetTargetOffsetX(this.TargetOffsetX.Value);
            }

            return this.EvaluateProgress();
        }

        protected override void OnEnd()
        {
            if (this.started && this.chase != null && this.chase.IsRunning)
            {
                this.chase.Cancel();
            }

            this.chase = null;
            this.targetSensor = null;
            this.started = false;
        }

        private Status EvaluateProgress()
        {
            if (this.chase == null)
            {
                return Status.Failure;
            }

            if (this.targetSensor == null || this.targetSensor.PlayerTarget == null)
            {
                this.chase.Cancel();
                return Status.Failure;
            }

            var maxDist = this.MaxChaseDistance != null ? this.MaxChaseDistance.Value : 0f;
            if (maxDist > 0f && this.targetSensor.DistanceToPlayer > maxDist)
            {
                this.chase.Cancel();
                return Status.Failure;
            }

            if (this.chase.HasReachedTarget)
            {
                this.chase.Cancel();
                this.targetSensor.Refresh();
                return Status.Success;
            }

            return this.chase.IsRunning ? Status.Running : Status.Failure;
        }
    }
}
