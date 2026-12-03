using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.Behavior
{
    /// <summary>
    /// Waits until the boss has finished its phase-scaled rest between attacks.
    /// </summary>
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Boss Rest",
        description: "Succeeds once the boss is ready for its next attack. Rest length shrinks as phases escalate.",
        story: "Boss catches its breath",
        category: "Action/Boss",
        id: "b0a522a11ac04f0ea7c2b0551ac02204")]
    public partial class BossRestAction : Action
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        private BossController boss;

        protected override Status OnStart()
        {
            var self = this.Self != null ? this.Self.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            this.boss = self != null ? self.GetComponent<BossController>() : null;
            return this.boss == null ? Status.Failure : Status.Running;
        }

        protected override Status OnUpdate()
        {
            if (this.boss == null)
            {
                return Status.Failure;
            }

            return this.boss.CanBeginAttack ? Status.Success : Status.Running;
        }

        protected override void OnEnd()
        {
            this.boss = null;
        }
    }
}
