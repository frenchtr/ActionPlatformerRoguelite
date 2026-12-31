using System;
using System.Collections.Generic;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Encounters
{
    /// <summary>
    /// Enemies that appear together in one wave, and how the mix repeats.
    /// Cost comes from the shared <see cref="SpawnTable"/>.
    /// </summary>
    [CreateAssetMenu(
        fileName = "Formation",
        menuName = "Action Platformer/Room/Formation")]
    public sealed class Formation : ScriptableObject
    {
        [SerializeField]
        private FormationMember[] members = Array.Empty<FormationMember>();

        public IReadOnlyList<FormationMember> Members =>
            this.members ?? Array.Empty<FormationMember>();
    }
}
