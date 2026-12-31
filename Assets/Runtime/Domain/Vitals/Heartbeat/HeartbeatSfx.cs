using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Heartbeat
{
    /// <summary>
    /// Scene host for <see cref="HeartbeatSfxPlayer"/>. Assign the In and Out cues.
    /// Each cue's resource should be the Audio Random Container for that half of the beat.
    /// </summary>
    public sealed class HeartbeatSfx : MonoBehaviour
    {
        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private SoundCue heartbeatIn;

        [SerializeField]
        private SoundCue heartbeatOut;

        private HeartbeatSfxPlayer player;

        private void OnEnable()
        {
            this.player?.Dispose();
            this.player = null;

            if (this.signalBus == null)
            {
                Debug.LogError("[HeartbeatSfx] ScriptableSignalBus is not assigned.", this);
                return;
            }

            this.player = new HeartbeatSfxPlayer(
                this.audioService,
                this.signalBus,
                this.heartbeatIn,
                this.heartbeatOut);
        }

        private void OnDisable()
        {
            this.player?.Dispose();
            this.player = null;
        }
    }
}
