namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Mixer snapshot contract. Names in <see cref="DefaultAudioMixerContract"/> must match
    /// the authored snapshots on DefaultAudioMixer.
    /// </summary>
    public enum AudioSnapshotId
    {
        Gameplay = 0,
        Paused = 1,
        Boss = 2,
        RunEnd = 3,
    }
}
