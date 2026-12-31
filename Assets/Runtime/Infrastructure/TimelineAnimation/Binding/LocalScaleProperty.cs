using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding
{
    public sealed class LocalScaleProperty : IAnimatedProperty<Vector3>
    {
        private readonly Transform transform;

        public LocalScaleProperty(Transform transform)
        {
            this.transform = transform;
        }

        public Vector3 Read()
        {
            return this.transform.localScale;
        }

        public void Write(Vector3 value)
        {
            this.transform.localScale = value;
        }
    }
}
