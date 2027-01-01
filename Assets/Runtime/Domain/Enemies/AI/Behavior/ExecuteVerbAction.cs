using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior
{
    /// <summary>
    /// Executes a polymorphic <see cref="AIVerbBase"/> component provided directly via a
    /// Blackboard variable (e.g. <c>IdleVerb</c>, <c>PhaseTransitionVerb</c>, <c>SupportVerb</c>,
    /// <c>DetonateVerb</c>).
    /// </summary>
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Execute Verb",
        description: "Runs an AIVerbBase component referenced via Blackboard, checking CanActivate, applying facing policy, and recording LastExecutedVerb.",
        story: "[Self] executes [Verb]",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0020")]
    public sealed partial class ExecuteVerbAction : Action
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        [SerializeReference]
        public BlackboardVariable<AIVerbBase> Verb;

        [SerializeReference]
        public BlackboardVariable<AIVerbBase> LastExecutedVerb;

        [SerializeReference]
        public BlackboardVariable<bool> AvoidRepeat;

        [SerializeReference]
        public BlackboardVariable<bool> RecordAsLastVerb;

        private AIVerbBase activeVerb;
        private GameObject self;
        private bool started;
        private bool waitingToFace;

        protected override Status OnStart()
        {
            var self = this.Self != null ? this.Self.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            var verb = this.Verb != null ? this.Verb.Value : null;
            if (self == null || verb == null || !verb.CanActivate)
            {
                return Status.Failure;
            }

            var avoidRepeat = this.AvoidRepeat != null && this.AvoidRepeat.Value;
            if (avoidRepeat && this.LastExecutedVerb != null && ReferenceEquals(this.LastExecutedVerb.Value, verb))
            {
                return Status.Failure;
            }

            ExecuteVerbActionBase<AIVerbBase>.ApplyFacingPolicy(self, verb.FacingPolicy);
            this.self = self;
            this.activeVerb = verb;
            if (ExecuteVerbActionBase<AIVerbBase>.IsTurning(self))
            {
                this.waitingToFace = true;
                this.started = true;
                return Status.Running;
            }

            if (!verb.TryBegin())
            {
                return Status.Failure;
            }

            var shouldRecord = this.RecordAsLastVerb == null || this.RecordAsLastVerb.Value;
            if (shouldRecord && this.LastExecutedVerb != null)
            {
                this.LastExecutedVerb.Value = verb;
            }

            this.activeVerb = verb;
            this.started = true;
            return this.activeVerb.IsRunning ? Status.Running : Status.Success;
        }

        protected override Status OnUpdate()
        {
            if (this.activeVerb == null)
            {
                return Status.Failure;
            }

            if (this.waitingToFace)
            {
                ExecuteVerbActionBase<AIVerbBase>.ApplyFacingPolicy(this.self, this.activeVerb.FacingPolicy);
                if (ExecuteVerbActionBase<AIVerbBase>.IsTurning(this.self))
                {
                    return Status.Running;
                }

                this.waitingToFace = false;
                if (!this.activeVerb.TryBegin())
                {
                    return Status.Failure;
                }

                var shouldRecord = this.RecordAsLastVerb == null || this.RecordAsLastVerb.Value;
                if (shouldRecord && this.LastExecutedVerb != null)
                {
                    this.LastExecutedVerb.Value = this.activeVerb;
                }
            }

            return this.activeVerb.IsRunning ? Status.Running : Status.Success;
        }

        protected override void OnEnd()
        {
            if (this.started && this.activeVerb != null && this.activeVerb.IsRunning)
            {
                this.activeVerb.Cancel();
            }

            this.activeVerb = null;
            this.self = null;
            this.started = false;
            this.waitingToFace = false;
        }
    }
}
