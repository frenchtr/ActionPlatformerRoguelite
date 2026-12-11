namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    public interface IRunHost
    {
        bool TryGet<T>(out T capability) where T : class;
    }
}
