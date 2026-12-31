namespace TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression
{
    public interface IMetaProgressStore
    {
        MetaProgressData Load();

        void Save(MetaProgressData data);
    }
}
