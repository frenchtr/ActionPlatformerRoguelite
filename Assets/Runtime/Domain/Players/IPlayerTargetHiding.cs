namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    /// <summary>
    /// Marks an entity the enemies must not see while the flag is set, such as a
    /// player with the Invisibility Condition.
    /// </summary>
    public interface IPlayerTargetHiding
    {
        bool IsHiddenFromEnemies { get; }
    }
}
