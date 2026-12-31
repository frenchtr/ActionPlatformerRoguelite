using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using PlayerHealth = TravisRFrench.ActionPlatformerRoguelite.Domain.Health.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Heartbeat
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
        [Tooltip("Health percent to the in-to-out gap. 0 is no gap. 1 is In To Out Seconds.")]
        private AnimationCurve inToOutByHealth = HeartbeatCurves.InToOutByHealth();

        [SerializeField]
        [Min(0f)]
        [Tooltip("Seconds between an In and its Out when In To Out By Health is 1.")]
        private float inToOutSeconds = HeartbeatCurves.DefaultInToOutSeconds;

        [SerializeField]
        [Tooltip("Health percent to the rest after an Out. 0 is no rest. 1 is Rest Seconds.")]
        private AnimationCurve restByHealth = HeartbeatCurves.RestByHealth();

        [SerializeField]
        [Min(0f)]
        [Tooltip("Seconds of rest after an Out when Rest By Health is 1.")]
        private float restSeconds = HeartbeatCurves.DefaultRestSeconds;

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
            var delta = Mathf.Clamp(UnityEngine.Time.deltaTime, 0f, MaxFrameSeconds);
            this.clock.Tick(
                delta,
                ((IHealth)health).GetPercentage(),
                this.volumeByHealth,
                this.inToOutByHealth,
                this.inToOutSeconds,
                this.restByHealth,
                this.restSeconds,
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
