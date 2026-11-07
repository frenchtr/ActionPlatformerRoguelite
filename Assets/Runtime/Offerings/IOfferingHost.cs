namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    public interface IOfferingHost
    {
        bool TryGet<T>(out T capability) where T : class;
    }
}
