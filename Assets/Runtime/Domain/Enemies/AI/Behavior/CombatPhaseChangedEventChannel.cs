using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.Behavior
{
#if UNITY_EDITOR
    [CreateAssetMenu(menuName = "Behavior/Event Channels/Combat Phase Changed")]
#endif
    [Serializable, GeneratePropertyBag]
    [EventChannelDescription(
        name: "CombatPhaseChanged",
        message: "Combat phase changed to [Phase]",
        description: "Fires when an AI entity advances into a new combat phase.",
        category: "Events/AI",
        id: "9c8d2a7e4f504a89b1c2d3e4f5061701")]
    public sealed partial class CombatPhaseChangedEventChannel : EventChannel<CombatPhase>
    {
    }
}
