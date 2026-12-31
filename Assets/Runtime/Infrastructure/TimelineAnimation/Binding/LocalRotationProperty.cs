using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation.Binding
{
    public sealed class LocalRotationProperty : IAnimatedProperty<Quaternion>
    {
        private readonly Transform transform;

        public LocalRotationProperty(Transform transform)
        {
            this.transform = transform;
        }

        public Quaternion Read()
        {
            return this.transform.localRotation;
        }

        public void Write(Quaternion value)
        {
            this.transform.localRotation = value;
        }
    }
}
