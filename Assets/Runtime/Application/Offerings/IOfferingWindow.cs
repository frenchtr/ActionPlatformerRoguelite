namespace TravisRFrench.ActionPlatformerRoguelite.Application.Offerings
{
    /// <summary>
    /// UI port for the Offering Window. Offerings asks UI to show a Hand and to commit
    /// or reroll a choice. UI reports whether a blocking screen is open. Offerings does
    /// not own overlay stacking.
    /// </summary>
    public interface IOfferingWindow
    {
        /// <summary>
        /// True when UI can show an Offering Window. False while a blocking screen is open.
        /// </summary>
        bool CanOpenOfferingWindow { get; }

        /// <summary>
        /// True while the Offering Window is showing a Hand.
        /// </summary>
        bool IsOfferingWindowOpen { get; }

        /// <summary>
        /// Shows a Hand of <paramref name="kind"/>. Returns false when the draw is empty
        /// or the window cannot open.
        /// </summary>
        bool TryShowHand(OfferingHandKind kind);

        /// <summary>
        /// Commits the open Hand choice at <paramref name="index"/>.
        /// </summary>
        bool TryCommitChoice(int index);

        /// <summary>
        /// Rerolls the open Hand choice at <paramref name="index"/>.
        /// </summary>
        bool TryReroll(int index);
    }
}
