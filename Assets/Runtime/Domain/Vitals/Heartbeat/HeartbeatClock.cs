using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Heartbeat
{
    /// <summary>
    /// In, then the in-to-out gap, then Out, then rest, then In again.
    /// A silent volume curve holds the clock idle. Crossing into audible health fires In immediately.
    /// An In that already started still closes with Out, so a listener can release a pulse after a heal.
    /// </summary>
    public sealed class HeartbeatClock
    {
        public const float MinimumPhaseSeconds = 0.02f;

        public const float SilentVolume = 0.001f;

        private const int MaxBeatsPerTick = 8;

        private enum Phase
        {
            Idle = 0,
            AfterIn = 1,
            AfterOut = 2,
        }

        private Phase phase = Phase.Idle;

        private float elapsed;

        public void Reset()
        {
            this.phase = Phase.Idle;
            this.elapsed = 0f;
        }

        public void Tick(
            float deltaTime,
            float healthPercentage,
            AnimationCurve volumeByHealth,
            AnimationCurve inToOutByHealth,
            float inToOutSeconds,
            AnimationCurve restByHealth,
            float restSeconds,
            List<HeartbeatPulse> beats)
        {
            if (beats == null)
            {
                return;
            }

            if (deltaTime < 0f)
            {
                deltaTime = 0f;
            }

            healthPercentage = Mathf.Clamp01(healthPercentage);
            var volume = HeartbeatCurves.EvaluateVolume(volumeByHealth, healthPercentage);
            var remaining = deltaTime;
            var guard = 0;

            while (guard++ < MaxBeatsPerTick)
            {
                if (this.phase == Phase.Idle)
                {
                    if (volume <= SilentVolume)
                    {
                        return;
                    }

                    beats.Add(new HeartbeatPulse(HeartbeatBeat.In, volume, healthPercentage));
                    this.phase = Phase.AfterIn;
                    this.elapsed = 0f;
                    if (remaining <= 0f)
                    {
                        return;
                    }

                    continue;
                }

                // A heal during rest drops the next In. The Out that started this rest already fired.
                if (this.phase == Phase.AfterOut && volume <= SilentVolume)
                {
                    this.phase = Phase.Idle;
                    this.elapsed = 0f;
                    return;
                }

                var duration = this.phase == Phase.AfterIn
                    ? HeartbeatCurves.EvaluateSeconds(
                        inToOutByHealth,
                        healthPercentage,
                        inToOutSeconds,
                        HeartbeatCurves.FallbackInToOutSeconds)
                    : HeartbeatCurves.EvaluateSeconds(
                        restByHealth,
                        healthPercentage,
                        restSeconds,
                        HeartbeatCurves.FallbackRestSeconds);

                var needed = duration - this.elapsed;
                if (remaining < needed)
                {
                    this.elapsed += remaining;
                    return;
                }

                remaining -= needed;
                this.elapsed = 0f;
                if (this.phase == Phase.AfterIn)
                {
                    volume = HeartbeatCurves.EvaluateVolume(volumeByHealth, healthPercentage);
                    beats.Add(new HeartbeatPulse(HeartbeatBeat.Out, volume, healthPercentage));
                    this.phase = Phase.AfterOut;
                    continue;
                }

                volume = HeartbeatCurves.EvaluateVolume(volumeByHealth, healthPercentage);
                if (volume <= SilentVolume)
                {
                    this.phase = Phase.Idle;
                    return;
                }

                beats.Add(new HeartbeatPulse(HeartbeatBeat.In, volume, healthPercentage));
                this.phase = Phase.AfterIn;
            }
        }
    }
}
