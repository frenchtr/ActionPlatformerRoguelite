namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    /// <summary>
    /// Boons already applied during the current run. Cleared with the boon build.
    /// </summary>
    public interface ITakenBoons
    {
        bool Contains(IBoon boon);

        void Mark(IBoon boon);

        void Clear();
    }
}
