namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    /// <summary>
    /// Offerings already applied during the current run. Cleared with the offering build.
    /// </summary>
    public interface ITakenOfferings
    {
        bool Contains(IOffering offering);

        void Mark(IOffering offering);

        void Clear();
    }
}
