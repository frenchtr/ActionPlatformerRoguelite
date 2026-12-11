namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    public interface IAudioService
    {
        void Play(SoundCue cue);

        /// <summary>
        /// Plays <paramref name="cue"/> at a linear volume. Values outside 0..1 are clamped.
        /// </summary>
        void Play(SoundCue cue, float volume);

        /// <summary>
        /// Plays <paramref name="cue"/> on a spatial voice at <paramref name="worldPosition"/>.
        /// One-shots from different emitters are not gated by the cue's shared interval.
        /// </summary>
        void PlayAt(SoundCue cue, UnityEngine.Vector3 worldPosition);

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
