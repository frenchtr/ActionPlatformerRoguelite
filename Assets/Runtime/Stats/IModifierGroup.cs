namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats
{
    /// <summary>
    /// Key that identifies a modifier group and its evaluation priority.
    /// Lower <see cref="Priority"/> values are applied first.
    /// </summary>
    public interface IModifierGroup
    {
        int Priority { get; }
    }
}
