using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Execute Slam Barrage",
        description: "Resolves SlamBarrageBehaviour on Self via GetComponent, verifies CanActivate, and executes it.",
        story: "[Self] executes Slam Barrage",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0034")]
    public sealed partial class ExecuteSlamBarrageAction : ExecuteVerbActionBase<SlamBarrageBehaviour>
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        [SerializeReference]
        public BlackboardVariable<AIVerbBase> LastExecutedVerb;

        [SerializeReference]
        public BlackboardVariable<bool> AvoidRepeat;

        [SerializeReference]
        public BlackboardVariable<bool> RecordAsLastVerb;

        protected override BlackboardVariable<GameObject> SelfVariable => this.Self;

        protected override BlackboardVariable<AIVerbBase> LastExecutedVerbVariable => this.LastExecutedVerb;

        protected override BlackboardVariable<bool> AvoidRepeatVariable => this.AvoidRepeat;

        protected override BlackboardVariable<bool> RecordAsLastVerbVariable => this.RecordAsLastVerb;
    }
}
