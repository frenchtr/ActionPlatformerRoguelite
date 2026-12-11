namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Mixer bus contract. Parent groups are snapshot-ducked; playback and exposed trims
    /// land on the matching child group in <see cref="DefaultAudioMixerContract"/>.
    /// <see cref="SfxImpact"/>, <see cref="SfxWhoosh"/>, and <see cref="SfxFoley"/> are
    /// children of SFX Trim and share the exposed SFXTrim slider.
    /// </summary>
    public enum AudioBus
    {
        Master = 0,
        Music = 1,
        Ambience = 2,
        Stinger = 3,
        Sfx = 4,
        Ui = 5,
        SfxImpact = 6,
        SfxWhoosh = 7,
        SfxFoley = 8,
    }
}
