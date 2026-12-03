using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "AI Has Behaviour Capability",
        category: "Conditions/AI",
        story: "[Self] has enabled capability [Move]",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0014")]
    public sealed partial class HasBehaviourCapabilityCondition : Condition
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        [SerializeReference]
        public BlackboardVariable<CombatMoveId> Move;

        public override bool IsTrue()
        {
            var self = this.Self != null ? this.Self.Value : null;
            if (self == null && this.GameObject != null)
            {
                self = this.GameObject;
            }

            if (self == null || this.Move == null)
            {
                return false;
            }

            AICombatBehaviourBase behaviour = this.Move.Value switch
            {
                CombatMoveId.MeleeSlash => self.GetComponent<MeleeSlashBehaviour>(),
                CombatMoveId.ChargeAttack => self.GetComponent<ChargeAttackBehaviour>(),
                CombatMoveId.GroundSlam => self.GetComponent<GroundSlamBehaviour>(),
                CombatMoveId.LeapSlam => self.GetComponent<LeapSlamBehaviour>(),
                CombatMoveId.SlamBarrage => self.GetComponent<SlamBarrageBehaviour>(),
                CombatMoveId.BeamAttack => self.GetComponent<BeamAttackBehaviour>(),
                CombatMoveId.Warp => self.GetComponent<WarpBehaviour>(),
                _ => null,
            };

            return behaviour != null && behaviour.isActiveAndEnabled;
        }
    }
}
