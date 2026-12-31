namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies
{
    /// <summary>
    /// Enemies owner. Spawned enemy queries the rest of the game needs.
    /// </summary>
    public interface IEnemies
    {
        int LivingCount { get; }
    }
}
