using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation
{
    /// <summary>
    /// Identifies an animated transform channel for contribution buffering.
    /// </summary>
    public readonly struct PropertyKey : IEquatable<PropertyKey>
    {
        public PropertyKey(int targetInstanceId, TransformChannel channel)
        {
            this.TargetInstanceId = targetInstanceId;
            this.Channel = channel;
        }

        public int TargetInstanceId { get; }

        public TransformChannel Channel { get; }

        public bool Equals(PropertyKey other)
        {
            return this.TargetInstanceId == other.TargetInstanceId && this.Channel == other.Channel;
        }

        public override bool Equals(object obj)
        {
            return obj is PropertyKey other && this.Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (this.TargetInstanceId * 397) ^ (int)this.Channel;
            }
        }
    }
}
