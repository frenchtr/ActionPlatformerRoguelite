namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Encounter content that can report a finite wave list. Boss fights do not implement this.
    /// </summary>
    public interface IWaveProgressSource
    {
        bool TryCopyWaveProgress(out WaveProgress progress);
    }
}
