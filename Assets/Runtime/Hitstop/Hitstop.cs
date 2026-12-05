using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Hitstop
{
    /// <summary>
    /// Tracks an active hitstop request. Refresh keeps the stronger (lower) scale
    /// and the longer remaining unscaled duration.
    /// </summary>
    public sealed class Hitstop
    {
        public bool IsActive => this.RemainingUnscaled > 0f;

        public float Scale { get; private set; } = 1f;

        public float RemainingUnscaled { get; private set; }

        public void Request(float scale, float durationUnscaled)
        {
            scale = Mathf.Clamp(scale, 0f, 1f);
            durationUnscaled = Mathf.Max(0f, durationUnscaled);
            if (durationUnscaled <= 0f)
            {
                return;
            }

            if (!this.IsActive)
            {
                this.Scale = scale;
                this.RemainingUnscaled = durationUnscaled;
                return;
            }

            this.Scale = Mathf.Min(this.Scale, scale);
            this.RemainingUnscaled = Mathf.Max(this.RemainingUnscaled, durationUnscaled);
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (!this.IsActive)
            {
                return;
            }

            this.RemainingUnscaled = Mathf.Max(0f, this.RemainingUnscaled - Mathf.Max(0f, unscaledDeltaTime));
            if (!this.IsActive)
            {
                this.Scale = 1f;
            }
        }

        public void Cancel()
        {
            this.RemainingUnscaled = 0f;
            this.Scale = 1f;
        }
    }
}
