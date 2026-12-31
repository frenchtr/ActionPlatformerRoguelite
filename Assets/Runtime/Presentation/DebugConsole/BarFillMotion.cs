using PrimeTween;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole
{
    /// <summary>
    /// Eases a bar fill toward a target. OnGUI reads <see cref="Shown"/> after the tween.
    /// </summary>
    public sealed class BarFillMotion
    {
        private static readonly TweenSettings Motion = new(0.35f, Ease.OutCubic, useUnscaledTime: true);

        private Tween tween;
        private float target = -1f;

        public float Shown { get; private set; }

        public void SetTarget(float next)
        {
            next = Mathf.Clamp01(next);
            if (Mathf.Abs(this.target - next) <= 0.0001f)
            {
                return;
            }

            this.target = next;
            if (this.tween.isAlive)
            {
                this.tween.Stop();
            }

            if (Mathf.Abs(this.Shown - next) <= 0.0001f)
            {
                this.Shown = next;
                return;
            }

            var shown = this.Shown;
            this.tween = Tween.Custom(
                shown,
                next,
                Motion,
                value => this.Shown = value);
        }

        public void Complete()
        {
            if (this.tween.isAlive)
            {
                this.tween.Complete();
            }
        }

        public void Stop()
        {
            if (this.tween.isAlive)
            {
                this.tween.Stop();
            }
        }
    }
}
