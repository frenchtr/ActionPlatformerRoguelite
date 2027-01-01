using System;
using Unity.Behavior;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior
{
    /// <summary>
    /// Shared base for explicit direct-<c>GetComponent</c> AI verb Action nodes.
    /// Keeps every verb choice and fallback visible in the Behavior Graph while
    /// baking capability, affordance, facing policy, and anti-repeat checks into <see cref="OnStart"/>.
    /// </summary>
    [Serializable]
    public abstract class ExecuteVerbActionBase<TVerb> : Action
        where TVerb : AIVerbBase
    {
        private TVerb activeVerb;
        private GameObject self;
        private bool started;
        private bool waitingToFace;

        protected abstract BlackboardVariable<GameObject> SelfVariable { get; }

        protected virtual BlackboardVariable<AIVerbBase> LastExecutedVerbVariable => null;

        protected virtual BlackboardVariable<bool> AvoidRepeatVariable => null;

        protected virtual BlackboardVariable<bool> RecordAsLastVerbVariable => null;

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

            var verb = self.GetComponentInChildren<TVerb>();
            if (verb == null || !verb.CanActivate)
            {
                return Status.Failure;
            }

            var lastVar = this.LastExecutedVerbVariable;
            var avoidRepeat = this.AvoidRepeatVariable != null && this.AvoidRepeatVariable.Value;
            if (avoidRepeat && lastVar != null && ReferenceEquals(lastVar.Value, verb))
            {
                return Status.Failure;
            }

            ApplyFacingPolicy(self, verb.FacingPolicy);
            this.self = self;
            this.activeVerb = verb;
            if (IsTurning(self))
            {
                this.waitingToFace = true;
                this.started = true;
                return Status.Running;
            }

            if (!verb.TryBegin())
            {
                return Status.Failure;
            }

            var recordVar = this.RecordAsLastVerbVariable;
            var shouldRecord = recordVar == null || recordVar.Value;
            if (shouldRecord && lastVar != null)
            {
                lastVar.Value = verb;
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
                ApplyFacingPolicy(this.self, this.activeVerb.FacingPolicy);
                if (IsTurning(this.self))
                {
                    return Status.Running;
                }

                this.waitingToFace = false;
                if (!this.activeVerb.TryBegin())
                {
                    return Status.Failure;
                }

                var lastVar = this.LastExecutedVerbVariable;
                var recordVar = this.RecordAsLastVerbVariable;
                var shouldRecord = recordVar == null || recordVar.Value;
                if (shouldRecord && lastVar != null)
                {
                    lastVar.Value = this.activeVerb;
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

        internal static bool IsTurning(GameObject self)
        {
            var bridge = self != null ? self.GetComponent<AICommandBridge>() : null;
            return bridge != null && bridge.IsTurning;
        }

        internal static void ApplyFacingPolicy(GameObject self, VerbFacingPolicy policy)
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
