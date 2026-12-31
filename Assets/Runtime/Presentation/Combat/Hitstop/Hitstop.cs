using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.Hitstop
{
    /// <summary>
    /// Hard impact photograph: hold near-zero scale for an unscaled duration, then clear.
    /// No soft release — the freeze itself is the read.
    /// </summary>
    public sealed class Hitstop
    {
        public bool IsActive => this.RemainingUnscaled > 0f;

        public float Scale { get; private set; } = 1f;

        public float RemainingUnscaled { get; private set; }

        /// <summary>
        /// Scale to apply this frame while active (1 when idle).
        /// </summary>
        public float CurrentScale => this.IsActive ? this.Scale : 1f;

        public void Request(float scale, float holdUnscaled)
        {
            scale = Mathf.Clamp(scale, 0f, 1f);
            holdUnscaled = Mathf.Max(0f, holdUnscaled);
            if (holdUnscaled <= 0f)
            {
                return;
            }

            if (!this.IsActive)
            {
                this.Scale = scale;
                this.RemainingUnscaled = holdUnscaled;
                return;
            }

            // Stronger (lower) scale wins; refresh hold with the longer remaining window.
            this.Scale = Mathf.Min(this.Scale, scale);
            this.RemainingUnscaled = Mathf.Max(this.RemainingUnscaled, holdUnscaled);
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
