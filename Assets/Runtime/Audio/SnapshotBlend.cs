using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio
{
    /// <summary>
    /// Weight of a mixer snapshot transition over real time.
    /// <see cref="UnityEngine.Audio.AudioMixer.TransitionToSnapshots"/> follows
    /// <see cref="Time.timeScale"/>, which is 0 while a pausing screen is open.
    /// </summary>
    public struct SnapshotBlend
    {
        public float Duration;
        public float Elapsed;

        public readonly float Weight =>
            this.Duration <= 0f ? 1f : Mathf.Clamp01(this.Elapsed / this.Duration);

        public readonly bool IsComplete => this.Weight >= 1f;

        public void Advance(float unscaledDelta)
        {
            this.Elapsed += Mathf.Max(0f, unscaledDelta);
        }
    }
}
