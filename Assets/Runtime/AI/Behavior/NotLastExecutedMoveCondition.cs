using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "AI Not Last Executed Move",
        category: "Conditions/AI",
        story: "[LastExecutedMove] is not [DisallowedMove]",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0013")]
    public sealed partial class NotLastExecutedMoveCondition : Condition
    {
        [SerializeReference]
        public BlackboardVariable<CombatMoveId> LastExecutedMove;

        [SerializeReference]
        public BlackboardVariable<CombatMoveId> DisallowedMove;

        public override bool IsTrue()
        {
            if (this.LastExecutedMove == null || this.DisallowedMove == null)
            {
                return true;
            }

            return this.LastExecutedMove.Value != this.DisallowedMove.Value;
        }
    }
}
