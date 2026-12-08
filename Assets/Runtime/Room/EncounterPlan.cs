using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Shared catalog of enemies a room can spend its wave budget on.
    /// </summary>
    [CreateAssetMenu(
        fileName = "EncounterPlan",
        menuName = "Action Platformer/Room/Encounter Plan")]
    public sealed class EncounterPlan : ScriptableObject
    {
        [SerializeField]
        private EncounterPlanEntry[] entries = Array.Empty<EncounterPlanEntry>();

        public IReadOnlyList<EncounterPlanEntry> Entries =>
            this.entries ?? Array.Empty<EncounterPlanEntry>();
    }
}
