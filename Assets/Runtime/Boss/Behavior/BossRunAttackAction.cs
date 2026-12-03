using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.Behavior
{
    /// <summary>
    /// Behavior Action that starts one boss attack and waits until the combat scheduler is idle.
    /// Waits for the boss to finish resting first. Requesting <see cref="BossAttackKind.Auto"/>
    /// lets the boss pick the most effective attack for the situation.
    /// </summary>
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Boss Run Attack",
        description: "Begins a boss attack and succeeds when the attack finishes recovery. Auto lets the boss choose.",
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
                Debug.LogWarning("[BossRunAttackAction] Missing Self GameObject.");
                return Status.Failure;
            }

            this.boss = self.GetComponent<BossController>();
            if (this.boss == null)
            {
                Debug.LogWarning("[BossRunAttackAction] Self has no BossController.", self);
                return Status.Failure;
            }

            this.started = false;
            return Status.Running;
        }

        protected override Status OnUpdate()
        {
            if (this.boss == null)
            {
                return Status.Failure;
            }

            if (!this.started)
            {
                if (!this.boss.CanBeginAttack)
                {
                    return Status.Running;
                }

                var kind = this.AttackKind != null ? this.AttackKind.Value : BossAttackKind.Auto;
                if (!this.boss.BeginAttack(kind))
                {
                    return Status.Failure;
                }

                this.started = true;
                return Status.Running;
            }

            return this.boss.IsBusy ? Status.Running : Status.Success;
        }

        protected override void OnEnd()
        {
            this.boss = null;
            this.started = false;
        }
    }
}
