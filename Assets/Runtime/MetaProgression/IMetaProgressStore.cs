namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression
{
    public interface IMetaProgressStore
    {
        MetaProgressData Load();

        void Save(MetaProgressData data);
    }
}
