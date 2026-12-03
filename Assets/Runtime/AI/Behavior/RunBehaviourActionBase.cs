using System;
using Unity.Behavior;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior
{
    /// <summary>
    /// Shared execution wrapper for thin Unity Behavior Action nodes driving modular
    /// <see cref="IAIBehaviour"/> components.
    /// </summary>
    [Serializable]
    public abstract class RunBehaviourActionBase<TBehaviour> : Action
        where TBehaviour : MonoBehaviour, IAIBehaviour
    {
        private TBehaviour behaviour;
        private bool started;

        protected abstract BlackboardVariable<GameObject> SelfVariable { get; }

        protected virtual BlackboardVariable<CombatMoveId> LastMoveVariable => null;

        protected virtual CombatMoveId MoveId => CombatMoveId.None;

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

            this.behaviour = self.GetComponent<TBehaviour>();
            if (this.behaviour == null || !this.behaviour.CanRun)
            {
                return Status.Failure;
            }

            if (!this.behaviour.Begin())
            {
                return Status.Failure;
            }

            this.started = true;
            if (this.LastMoveVariable != null && this.MoveId != CombatMoveId.None)
            {
                this.LastMoveVariable.Value = this.MoveId;
            }

            return this.behaviour.IsRunning ? Status.Running : Status.Success;
        }

        protected override Status OnUpdate()
        {
            if (this.behaviour == null)
            {
                return Status.Failure;
            }

            return this.behaviour.IsRunning ? Status.Running : Status.Success;
        }

        protected override void OnEnd()
        {
            if (this.started && this.behaviour != null && this.behaviour.IsRunning)
            {
                this.behaviour.Cancel();
            }

            this.behaviour = null;
            this.started = false;
        }
    }
}
