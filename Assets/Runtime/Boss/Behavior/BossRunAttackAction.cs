using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.Behavior
{
    /// <summary>
    /// Behavior Action that starts one boss attack and waits until the combat scheduler is idle.
    /// </summary>
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Boss Run Attack",
        description: "Begins a boss attack and succeeds when the attack finishes recovery.",
        story: "Boss runs [AttackKind] attack",
        category: "Action/Boss",
        id: "b0a522a11ac04f0ea7c2b0551ac02201")]
    public partial class BossRunAttackAction : Action
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        [SerializeReference]
        public BlackboardVariable<BossAttackKind> AttackKind;

        private BossController boss;

        protected override Status OnStart()
        {
            var self = this.Self != null ? this.Self.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            if (self == null)
            {
                Debug.LogWarning("[BossRunAttackAction] Missing Self GameObject.");
                return Status.Failure;
            }

            this.boss = self.GetComponent<BossController>();
            if (this.boss == null)
            {
                Debug.LogWarning("[BossRunAttackAction] Self has no BossController.", self);
                return Status.Failure;
            }

            var kind = this.AttackKind != null ? this.AttackKind.Value : BossAttackKind.Slash;
            if (!this.boss.BeginAttack(kind))
            {
                return Status.Failure;
            }

            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            if (this.boss == null)
            {
                return Status.Failure;
            }

            return this.boss.IsBusy ? Status.Running : Status.Success;
        }

        protected override void OnEnd()
        {
            this.boss = null;
        }
    }
}
