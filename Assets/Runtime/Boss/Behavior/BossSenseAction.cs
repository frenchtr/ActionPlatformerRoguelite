using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss.Behavior
{
    /// <summary>
    /// Copies the boss's current <see cref="BossSituation"/> into blackboard variables so graph
    /// conditions (distance checks, health checks, phase switches) can branch on them.
    /// Unlinked outputs are simply skipped.
    /// </summary>
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Boss Sense",
        description: "Reads distance to the player, vertical offset, health ratio and phase into blackboard variables.",
        story: "Boss senses the player: distance [Distance], height [HeightOffset], health [HealthRatio], phase [Phase]",
        category: "Action/Boss",
        id: "b0a522a11ac04f0ea7c2b0551ac02202")]
    public partial class BossSenseAction : Action
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        [SerializeReference]
        public BlackboardVariable<float> Distance;

        [SerializeReference]
        public BlackboardVariable<float> HeightOffset;

        [SerializeReference]
        public BlackboardVariable<float> HealthRatio;

        [SerializeReference]
        public BlackboardVariable<int> Phase;

        protected override Status OnStart()
        {
            var self = this.Self != null ? this.Self.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            var boss = self != null ? self.GetComponent<BossController>() : null;
            if (boss == null)
            {
                return Status.Failure;
            }

            var situation = boss.Sense();
            if (this.Distance != null)
            {
                this.Distance.Value = situation.HorizontalDistance;
            }

            if (this.HeightOffset != null)
            {
                this.HeightOffset.Value = situation.VerticalOffset;
            }

            if (this.HealthRatio != null)
            {
                this.HealthRatio.Value = situation.HealthRatio;
            }

            if (this.Phase != null)
            {
                this.Phase.Value = situation.PhaseIndex;
            }

            return Status.Success;
        }
    }
}
