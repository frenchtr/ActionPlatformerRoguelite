using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding
{
    public sealed class LocalPositionProperty : IAnimatedProperty<Vector3>
    {
        private readonly Transform transform;

        public LocalPositionProperty(Transform transform)
        {
            this.transform = transform;
        }

        public Vector3 Read()
        {
            return this.transform.localPosition;
        }

        public void Write(Vector3 value)
        {
            this.transform.localPosition = value;
        }
    }
}
