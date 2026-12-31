using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings
{
    /// <summary>
    /// One Pity update produced by a draw. A draw reports the change in its result
    /// instead of mutating Pity while it picks cards.
    /// </summary>
    public readonly struct OfferingPityChange
    {
        public OfferingPityChange(OfferingEncounter encounter, OfferingSlot slot, bool owed)
        {
            this.Encounter = encounter;
            this.Slot = slot;
            this.Owed = owed;
        }

        public OfferingEncounter Encounter { get; }

        public OfferingSlot Slot { get; }

        /// <summary>True when the slot stays owed. False when the owed slot clears.</summary>
        public bool Owed { get; }
    }

    /// <summary>
    /// The Hand a draw produced and the Pity changes it implies.
    /// </summary>
    public sealed class OfferingDrawResult
    {
        public static readonly OfferingDrawResult Empty = new(
            Array.Empty<OfferingChoice>(),
            Array.Empty<OfferingPityChange>());

        public OfferingDrawResult(
            IReadOnlyList<OfferingChoice> choices,
            IReadOnlyList<OfferingPityChange> pityChanges)
        {
            this.Choices = choices ?? Array.Empty<OfferingChoice>();
            this.PityChanges = pityChanges ?? Array.Empty<OfferingPityChange>();
        }

        public IReadOnlyList<OfferingChoice> Choices { get; }

        public IReadOnlyList<OfferingPityChange> PityChanges { get; }

        public int Count => this.Choices.Count;

        public bool IsEmpty => this.Choices.Count == 0;
    }
}
