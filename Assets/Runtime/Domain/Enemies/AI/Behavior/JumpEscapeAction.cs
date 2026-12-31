using System;
using KinematicCharacterController;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior
{
    /// <summary>
    /// One committed ground hop toward the landing the stuck sensor already chose.
    /// </summary>
    [Serializable]
    public abstract class JumpEscapeActionBase : Action
    {
        private const float TakeoffTimeout = 0.45f;
        private const float ClearanceDistance = 0.35f;

        private AICommandBridge bridge;
        private StuckSensor sensor;
        private KinematicCharacterMotor motor;
        private bool started;
        private bool leftGround;
        private bool finished;
        private float elapsed;
        private float startX;
        private float startY;
        private int moveSign;

        protected abstract StuckEscape ExpectedEscape { get; }

        protected abstract BlackboardVariable<GameObject> SelfVariable { get; }

        protected override Status OnStart()
        {
            var self = this.SelfVariable != null ? this.SelfVariable.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            if (self == null)
            {
                return Status.Failure;
            }

            this.sensor = self.GetComponent<StuckSensor>();
            this.bridge = self.GetComponent<AICommandBridge>();
            this.motor = self.GetComponent<KinematicCharacterMotor>();
            if (this.sensor == null || this.bridge == null || this.sensor.Assessment.Escape != this.ExpectedEscape)
            {
                return Status.Failure;
            }

            this.moveSign = this.sensor.EscapeMoveSign >= 0 ? 1 : -1;
            this.startX = self.transform.position.x;
            this.startY = self.transform.position.y;
            this.elapsed = 0f;
            this.leftGround = false;
            this.finished = false;
            this.started = true;
            this.bridge.SetMoveX(this.moveSign);
            this.bridge.RequestJump();
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            if (!this.started || this.bridge == null)
            {
                return Status.Failure;
            }

            this.elapsed += UnityEngine.Time.deltaTime;
            this.bridge.SetMoveX(this.moveSign);
            var grounded = this.motor == null || this.motor.GroundingStatus.IsStableOnGround;
            if (!grounded)
            {
                this.leftGround = true;
                return Status.Running;
            }

            if (!this.leftGround)
            {
                if (this.elapsed >= TakeoffTimeout)
                {
                    return this.Finish(Status.Failure);
                }

                return Status.Running;
            }

            var self = this.SelfVariable != null ? this.SelfVariable.Value : this.GameObject;
            var position = self != null ? self.transform.position : Vector3.zero;
            var movedForward = (position.x - this.startX) * this.moveSign >= ClearanceDistance;
            var rose = position.y - this.startY >= ClearanceDistance;
            return this.Finish(movedForward || rose ? Status.Success : Status.Failure);
        }

        protected override void OnEnd()
        {
            if (this.started && !this.finished)
            {
                this.Finish(Status.Failure);
            }
        }

        private Status Finish(Status status)
        {
            if (this.finished)
            {
                return status;
            }

            this.finished = true;
            this.bridge?.ReleaseJump();
            this.bridge?.Stop();
            this.sensor?.NotifyHopFinished(this.ExpectedEscape);
            return status;
        }
    }

    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Jump Onto Platform",
        description: "Ground-jumps onto the platform that is blocking the chase.",
        story: "[Self] jumps onto the platform",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0101")]
    public sealed partial class JumpOntoPlatformAction : JumpEscapeActionBase
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        protected override StuckEscape ExpectedEscape => StuckEscape.JumpOnto;

        protected override BlackboardVariable<GameObject> SelfVariable => this.Self;
    }

    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Jump Across Gap",
        description: "Ground-jumps across the gap that is blocking the chase.",
        story: "[Self] jumps across the gap",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0102")]
    public sealed partial class JumpAcrossGapAction : JumpEscapeActionBase
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        protected override StuckEscape ExpectedEscape => StuckEscape.JumpAcross;

        protected override BlackboardVariable<GameObject> SelfVariable => this.Self;
    }

    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Jump Over Obstacle",
        description: "Ground-jumps over the low obstacle that stalled the chase.",
        story: "[Self] jumps over the obstacle",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0103")]
    public sealed partial class JumpOverObstacleAction : JumpEscapeActionBase
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        protected override StuckEscape ExpectedEscape => StuckEscape.JumpOver;

        protected override BlackboardVariable<GameObject> SelfVariable => this.Self;
    }
}
