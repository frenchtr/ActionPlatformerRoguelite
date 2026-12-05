using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Hitstop
{
    /// <summary>
    /// Hitstop envelope: hold at a dip scale, then ease back to 1.
    /// Hard snaps to near-zero read as hitch; release smoothing is the feel fix.
    /// </summary>
    public sealed class Hitstop
    {
        private enum Phase
        {
            Idle = 0,
            Hold = 1,
            Release = 2,
        }

        private Phase phase;
        private float targetScale = 1f;
        private float holdRemaining;
        private float releaseDuration;
        private float releaseElapsed;

        public bool IsActive => this.phase != Phase.Idle;

        /// <summary>
        /// Scale to apply this frame (1 = normal time).
        /// </summary>
        public float CurrentScale { get; private set; } = 1f;

        public void Request(float scale, float holdUnscaled, float releaseUnscaled)
        {
            scale = Mathf.Clamp(scale, 0f, 1f);
            holdUnscaled = Mathf.Max(0f, holdUnscaled);
            releaseUnscaled = Mathf.Max(0f, releaseUnscaled);
            if (holdUnscaled <= 0f && releaseUnscaled <= 0f)
            {
                return;
            }

            if (this.phase == Phase.Idle)
            {
                this.targetScale = scale;
                this.holdRemaining = holdUnscaled;
                this.releaseDuration = releaseUnscaled;
                this.releaseElapsed = 0f;
                this.phase = holdUnscaled > 0f ? Phase.Hold : Phase.Release;
                this.CurrentScale = holdUnscaled > 0f ? scale : this.EvaluateReleaseScale(0f);
                return;
            }

            // Stronger (lower) scale wins; refresh hold; keep the longer release tail.
            this.targetScale = Mathf.Min(this.targetScale, scale);
            this.holdRemaining = Mathf.Max(this.holdRemaining, holdUnscaled);
            this.releaseDuration = Mathf.Max(this.releaseDuration, releaseUnscaled);
            this.releaseElapsed = 0f;
            this.phase = this.holdRemaining > 0f ? Phase.Hold : Phase.Release;
            this.CurrentScale = this.phase == Phase.Hold
                ? this.targetScale
                : this.EvaluateReleaseScale(0f);
        }

        public void Tick(float unscaledDeltaTime)
        {
            if (!this.IsActive)
            {
                return;
            }

            var dt = Mathf.Max(0f, unscaledDeltaTime);
            if (this.phase == Phase.Hold)
            {
                this.holdRemaining = Mathf.Max(0f, this.holdRemaining - dt);
                this.CurrentScale = this.targetScale;
                if (this.holdRemaining > 0f)
                {
                    return;
                }

                if (this.releaseDuration <= 0f)
                {
                    this.Cancel();
                    return;
                }

                this.phase = Phase.Release;
                this.releaseElapsed = 0f;
            }

            this.releaseElapsed += dt;
            var t = this.releaseDuration > 0f
                ? Mathf.Clamp01(this.releaseElapsed / this.releaseDuration)
                : 1f;
            this.CurrentScale = this.EvaluateReleaseScale(t);
            if (t >= 1f)
            {
                this.Cancel();
            }
        }

        public void Cancel()
        {
            this.phase = Phase.Idle;
            this.targetScale = 1f;
            this.holdRemaining = 0f;
            this.releaseDuration = 0f;
            this.releaseElapsed = 0f;
            this.CurrentScale = 1f;
        }

        private float EvaluateReleaseScale(float normalizedTime)
        {
            // SmoothStep ease-out: leaves the dip without a hard frame hitch.
            var t = normalizedTime * normalizedTime * (3f - 2f * normalizedTime);
            return Mathf.Lerp(this.targetScale, 1f, t);
        }
    }
}
