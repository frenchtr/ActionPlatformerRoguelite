using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation
{
    /// <summary>
    /// Identifies an animated transform channel for contribution buffering.
    /// </summary>
    public readonly struct PropertyKey : IEquatable<PropertyKey>
    {
        public PropertyKey(EntityId targetEntityId, TransformChannel channel)
        {
            this.TargetEntityId = targetEntityId;
            this.Channel = channel;
        }

        public EntityId TargetEntityId { get; }

        public TransformChannel Channel { get; }

        public bool Equals(PropertyKey other)
        {
            return this.TargetEntityId == other.TargetEntityId && this.Channel == other.Channel;
        }

        public override bool Equals(object obj)
        {
            return obj is PropertyKey other && this.Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (this.TargetEntityId.GetHashCode() * 397) ^ (int)this.Channel;
            }
        }
    }
}
