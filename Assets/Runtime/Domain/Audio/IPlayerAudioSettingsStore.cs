namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Audio
{
    public interface IPlayerAudioSettingsStore
    {
        PlayerAudioSettings Load();

        void Save(PlayerAudioSettings settings);
    }
}
