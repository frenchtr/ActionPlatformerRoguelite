using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using PlayerHealth = TravisRFrench.ActionPlatformerRoguelite.Runtime.Health.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Heartbeat
{
    /// <summary>
    /// Samples the player's health and publishes <see cref="HeartbeatBeatSignal"/> on the shared bus.
    /// Playback and the blood vignette subscribe on their own.
    /// </summary>
    public sealed class HeartbeatDriver : MonoBehaviour
    {
        private const float MaxFrameSeconds = 0.1f;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        [Tooltip("Health percent (0 empty, 1 full) to linear beat volume. At or near 0 the heart is idle.")]
        private AnimationCurve volumeByHealth = HeartbeatCurves.VolumeByHealth();

        [SerializeField]
        [Tooltip("Health percent to seconds between an In and its Out.")]
        private AnimationCurve inToOutSecondsByHealth = HeartbeatCurves.InToOutSecondsByHealth();

        [SerializeField]
        [Tooltip("Health percent to seconds of rest after an Out, before the next In.")]
        private AnimationCurve restSecondsByHealth = HeartbeatCurves.RestSecondsByHealth();

        private readonly HeartbeatClock clock = new();

        private readonly List<HeartbeatPulse> pulses = new();

        private void Start()
        {
            if (this.signalBus == null)
            {
                Debug.LogError("[Heartbeat] ScriptableSignalBus is not assigned.", this);
            }

            if (this.playerService == null)
            {
                Debug.LogError("[Heartbeat] ScriptablePlayerService is not assigned.", this);
            }
        }

        private void Update()
        {
            var health = this.ResolveHealth();
            if (health == null || health.IsDead)
            {
                this.clock.Reset();
                return;
            }

            this.pulses.Clear();
            var delta = Mathf.Clamp(Time.deltaTime, 0f, MaxFrameSeconds);
            this.clock.Tick(
                delta,
                ((IHealth)health).GetPercentage(),
                this.volumeByHealth,
                this.inToOutSecondsByHealth,
                this.restSecondsByHealth,
                this.pulses);

            if (this.signalBus == null || this.pulses.Count == 0)
            {
                return;
            }

            ISignalBus bus = this.signalBus;
            for (var i = 0; i < this.pulses.Count; i++)
            {
                var pulse = this.pulses[i];
                bus.Publish(new HeartbeatBeatSignal
                {
                    Beat = pulse.Beat,
                    Volume = pulse.Volume,
                    HealthPercentage = pulse.HealthPercentage,
                });
            }
        }

        private PlayerHealth ResolveHealth()
        {
            var player = this.playerService != null ? this.playerService.Player : null;
            var behaviour = player != null ? player.Health : null;
            return behaviour != null ? behaviour.Health : null;
        }
    }
}
