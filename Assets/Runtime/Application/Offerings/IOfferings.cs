using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Offerings
{
    /// <summary>
    /// Offerings module interface. Owns Pending Offering policy: earn Hands, open the
    /// next level-up, commit or reroll a choice, and clear on a new Run or Run end.
    /// </summary>
    public interface IOfferings
    {
        event Action PendingLevelUpCountChanged;

        /// <summary>
        /// Unopened level-up Hands. Horde, Elite, and Boss Hands are not counted.
        /// </summary>
        int PendingLevelUpCount { get; }

        bool IsHandOpen { get; }

        /// <summary>
        /// Earns a Hand. Level-up Hands stay pending. Horde, Elite, and Boss Hands open when idle.
        /// Returns true when a Horde, Elite, or Boss Hand opened immediately.
        /// </summary>
        bool EarnHand(OfferingHandKind kind);

        /// <summary>
        /// Opens the next pending level-up Hand when the Offering Window can open.
        /// </summary>
        bool OpenNextLevelUp();

        /// <summary>
        /// Commits the open Hand choice at <paramref name="index"/>.
        /// </summary>
        bool CommitChoice(int index);

        /// <summary>
        /// Rerolls the open Hand choice at <paramref name="index"/>.
        /// </summary>
        bool Reroll(int index);

        /// <summary>
        /// UI reports that the Offering Window closed. Spends an open level-up Hand and
        /// drains waiting Horde, Elite, or Boss Hands.
        /// </summary>
        void NotifyHandClosed();

        /// <summary>
        /// Drops pending Hands and the open flag for a new Run or Run end.
        /// </summary>
        void ClearForNewRun();
    }
}
