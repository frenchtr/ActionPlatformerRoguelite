using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding
{
    public sealed class CanvasGroupAlphaProperty : IAnimatedProperty<float>
    {
        private readonly CanvasGroup canvasGroup;

        public CanvasGroupAlphaProperty(CanvasGroup canvasGroup)
        {
            this.canvasGroup = canvasGroup;
        }

        public float Read()
        {
            return this.canvasGroup.alpha;
        }

        public void Write(float value)
        {
            this.canvasGroup.alpha = value;
        }
    }
}
