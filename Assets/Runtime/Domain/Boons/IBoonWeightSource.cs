namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Per-pool offer weight. Missing entries use <see cref="BoonWeights.Default"/>.
    /// </summary>
    public interface IBoonWeightSource
    {
        float GetWeight(IBoon boon);
    }
}
