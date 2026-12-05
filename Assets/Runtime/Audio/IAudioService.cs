namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    public interface IAudioService
    {
        void Play(SoundCue cue);

        void Stop(SoundCue cue);

        /// <summary>
        /// Crossfade Music-bus playback to <paramref name="cue"/>.
        /// Pass null to fade out the current Music bed.
        /// Duration at or below zero hard-cuts. Cues with no resource are silence (no-op play).
        /// </summary>
        void Crossfade(SoundCue cue, float durationSeconds);

        void TransitionTo(AudioSnapshotId snapshot);

        void SetBusVolume(AudioBus bus, float linear01);
    }
}
