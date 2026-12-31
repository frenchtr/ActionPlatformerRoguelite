namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// Player capability bag used while offering apply still takes a host.
    /// Gold, Shop stock, and Boon clear are owned by their modules; they are not
    /// queried through this locator.
    /// </summary>
    public interface IRunHost
    {
        bool TryGet<T>(out T capability) where T : class;
    }
}
