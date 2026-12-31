using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding
{
    public sealed class RectAnchoredPositionProperty : IAnimatedProperty<Vector2>
    {
        private readonly RectTransform rectTransform;

        public RectAnchoredPositionProperty(RectTransform rectTransform)
        {
            this.rectTransform = rectTransform;
        }

        public Vector2 Read()
        {
            return this.rectTransform.anchoredPosition;
        }

        public void Write(Vector2 value)
        {
            this.rectTransform.anchoredPosition = value;
        }
    }
}
