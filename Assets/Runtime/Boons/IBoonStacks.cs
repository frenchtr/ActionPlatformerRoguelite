namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    /// <summary>
    /// How many times a stacking boon has been applied this run.
    /// </summary>
    public interface IBoonStacks
    {
        int Count(IBoon boon);

        void Note(IBoon boon);

        void Clear();
    }
}
