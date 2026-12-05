namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    public interface IAudioService
    {
        void Play(SoundCue cue);

        void Stop(SoundCue cue);

        void TransitionTo(AudioSnapshotId snapshot);

        void SetBusVolume(AudioBus bus, float linear01);
    }
}
