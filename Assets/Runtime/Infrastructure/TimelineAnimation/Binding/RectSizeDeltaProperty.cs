using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding
{
    public sealed class RectSizeDeltaProperty : IAnimatedProperty<Vector2>
    {
        private readonly RectTransform rectTransform;

        public RectSizeDeltaProperty(RectTransform rectTransform)
        {
            this.rectTransform = rectTransform;
        }

        public Vector2 Read()
        {
            return this.rectTransform.sizeDelta;
        }

        public void Write(Vector2 value)
        {
            this.rectTransform.sizeDelta = value;
        }
    }
}
