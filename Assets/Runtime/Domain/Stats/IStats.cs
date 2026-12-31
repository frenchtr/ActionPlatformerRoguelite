namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Stats
{
    /// <summary>
    /// Stats owner. Read and modify stats.
    /// </summary>
    public interface IStats
    {
        IStat Get(string id);
    }
}
