namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    public interface IPlayerAudioSettingsStore
    {
        PlayerAudioSettings Load();

        void Save(PlayerAudioSettings settings);
    }
}
