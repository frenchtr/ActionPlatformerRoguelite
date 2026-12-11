namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions
{
    /// <summary>
    /// Registers condition templates that should apply when this entity scores a kill.
    /// </summary>
    public interface IConditionOnKillRelay
    {
        void Add(IConditionTemplate template);

        void Clear();
    }
}
