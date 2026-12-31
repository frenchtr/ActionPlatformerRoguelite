namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Homes
{
    public interface IMetaProgressStore
    {
        MetaProgressData Load();

        void Save(MetaProgressData data);
    }
}
