using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI.Behavior
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "AI Not Last Executed Verb",
        story: "[LastExecutedVerb] is not [DisallowedVerb]",
        category: "Conditions/AI",
        id: "c10a4100a1f04c9a8b1e2d3f4a5c0005")]
    public sealed partial class NotLastExecutedVerbCondition : Condition
    {
        [SerializeReference]
        public BlackboardVariable<AIVerbTag> LastExecutedVerb;

        [SerializeReference]
        public BlackboardVariable<AIVerbTag> DisallowedVerb;

        public override bool IsTrue()
        {
            var last = this.LastExecutedVerb != null ? this.LastExecutedVerb.Value : null;
            var disallowed = this.DisallowedVerb != null ? this.DisallowedVerb.Value : null;
            return disallowed == null || last != disallowed;
        }
    }
}
