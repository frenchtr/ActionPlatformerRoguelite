using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Execute Verb",
        description: "Resolves an IAIVerb via AIVerbRegistry, verifies capability and affordance, applies its facing policy, and runs it.",
        story: "[Self] executes [Verb]",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0020")]
    public sealed partial class ExecuteVerbAction : Action
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        [SerializeReference]
        public BlackboardVariable<AIVerbTag> Verb;

        [SerializeReference]
        public BlackboardVariable<AIVerbTag> LastExecutedVerb;

        [SerializeReference]
        public BlackboardVariable<bool> RecordAsLastVerb;

        private IAIVerb activeVerb;
        private bool started;

        protected override Status OnStart()
        {
            var self = this.Self != null ? this.Self.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            var verbTag = this.Verb != null ? this.Verb.Value : null;
            if (self == null || verbTag == null)
            {
                return Status.Failure;
            }

            var registry = self.GetComponent<AIVerbRegistry>();
            if (registry == null || !registry.TryGetVerb(verbTag, out var verb) || verb == null || !verb.CanActivate)
            {
                return Status.Failure;
            }

            ApplyFacingPolicy(self, verb.FacingPolicy);

            if (!verb.TryBegin())
            {
                return Status.Failure;
            }

            var shouldRecord = this.RecordAsLastVerb == null || this.RecordAsLastVerb.Value;
            if (shouldRecord && this.LastExecutedVerb != null)
            {
                this.LastExecutedVerb.Value = verbTag;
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

            return this.activeVerb.IsRunning ? Status.Running : Status.Success;
        }

        protected override void OnEnd()
        {
            if (this.started && this.activeVerb != null && this.activeVerb.IsRunning)
            {
                this.activeVerb.Cancel();
            }

            this.activeVerb = null;
            this.started = false;
        }

        private static void ApplyFacingPolicy(GameObject self, VerbFacingPolicy policy)
        {
            if (policy == VerbFacingPolicy.None)
            {
                return;
            }

            var bridge = self.GetComponent<AICommandBridge>();
            if (bridge == null)
            {
                return;
            }

            if (policy == VerbFacingPolicy.FacePlayerTarget)
            {
                var targetSensor = self.GetComponent<PlayerTargetSensor>();
                if (targetSensor != null && targetSensor.PlayerTarget != null)
                {
                    bridge.FaceTarget(targetSensor.PlayerTarget);
                }

                return;
            }

            if (policy == VerbFacingPolicy.FaceSupportTarget)
            {
                var squadSensor = self.GetComponent<SquadMemberSensor>();
                if (squadSensor != null && squadSensor.SupportTarget != null)
                {
                    bridge.FaceTarget(squadSensor.SupportTarget.transform);
                }
            }
        }
    }
}
