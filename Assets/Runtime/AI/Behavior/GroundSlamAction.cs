using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Ground Slam",
        description: "Runs GroundSlamBehaviour and records GroundSlam in LastExecutedMove.",
        story: "[Self] performs Ground Slam (records [LastExecutedMove])",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0007")]
    public sealed partial class GroundSlamAction : RunBehaviourActionBase<GroundSlamBehaviour>
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        [SerializeReference]
        public BlackboardVariable<CombatMoveId> LastExecutedMove;

        protected override BlackboardVariable<GameObject> SelfVariable => this.Self;

        protected override BlackboardVariable<CombatMoveId> LastMoveVariable => this.LastExecutedMove;

        protected override CombatMoveId MoveId => CombatMoveId.GroundSlam;
    }
}
