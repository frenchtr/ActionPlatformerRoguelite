using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "AI Patrol",
        description: "Runs the entity's PatrolBehaviour continuously until interrupted.",
        story: "[Self] patrols",
        category: "Action/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5b0001")]
    public sealed partial class PatrolAction : RunBehaviourActionBase<PatrolBehaviour>
    {
        [SerializeReference]
        public BlackboardVariable<GameObject> Self;

        protected override BlackboardVariable<GameObject> SelfVariable => this.Self;
    }
}
