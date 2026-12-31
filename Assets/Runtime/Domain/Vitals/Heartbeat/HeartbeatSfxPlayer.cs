using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Heartbeat
{
    /// <summary>
    /// Plays the In container on an In beat and the Out container on an Out beat.
    /// Volume is the heartbeat's health curve. A silent beat plays nothing.
    /// </summary>
    public sealed class HeartbeatSfxPlayer : IDisposable
    {
        private readonly IAudioService audio;
        private readonly ISignalBus signalBus;
        private readonly SoundCue heartbeatIn;
        private readonly SoundCue heartbeatOut;

        public HeartbeatSfxPlayer(
            IAudioService audio,
            ISignalBus signalBus,
            SoundCue heartbeatIn,
            SoundCue heartbeatOut)
        {
            this.audio = audio;
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.heartbeatIn = heartbeatIn;
            this.heartbeatOut = heartbeatOut;
            this.signalBus.Subscribe<HeartbeatBeatSignal>(this.OnBeat);
        }

        public void Dispose()
        {
            this.signalBus.Unsubscribe<HeartbeatBeatSignal>(this.OnBeat);
        }

        private void OnBeat(HeartbeatBeatSignal signal)
        {
            if (this.audio == null || signal.Volume <= HeartbeatClock.SilentVolume)
            {
                return;
            }

            var cue = signal.Beat == HeartbeatBeat.In ? this.heartbeatIn : this.heartbeatOut;
            if (cue == null)
            {
                return;
            }

            this.audio.Play(cue, signal.Volume);
        }
    }
}
