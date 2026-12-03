using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.Behavior
{
    /// <summary>
    /// Asks the boss which move suits the current situation and stores it in a blackboard
    /// variable, ready for a Switch on attack kind or a Boss Run Attack node.
    /// </summary>
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Boss Choose Attack",
        description: "Scores every move for the current situation and writes the best pick to a variable.",
        story: "Boss chooses [AttackKind] for the situation",
        category: "Action/Boss",
        id: "b0a522a11ac04f0ea7c2b0551ac02203")]
    public partial class BossChooseAttackAction : Action
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        [SerializeReference]
        public BlackboardVariable<BossAttackKind> AttackKind;

        protected override Status OnStart()
        {
            var self = this.Self != null ? this.Self.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            var boss = self != null ? self.GetComponent<BossController>() : null;
            if (boss == null || this.AttackKind == null)
            {
                return Status.Failure;
            }

            this.AttackKind.Value = boss.ChooseAttack();
            return Status.Success;
        }
    }
}
