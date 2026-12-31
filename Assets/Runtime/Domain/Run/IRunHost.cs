namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Run
{
    public interface IRunHost
    {
        bool TryGet<T>(out T capability) where T : class;
    }
}
