using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.TimelineAnimation
{
    /// <summary>
    /// Identifies an animated property on a target for contribution buffering.
    /// </summary>
    public readonly struct PropertyKey : IEquatable<PropertyKey>
    {
        public PropertyKey(EntityId targetEntityId, AnimatedPropertyKind kind)
        {
            this.TargetEntityId = targetEntityId;
            this.Kind = kind;
        }

        public EntityId TargetEntityId { get; }

        public AnimatedPropertyKind Kind { get; }

        public bool Equals(PropertyKey other)
        {
            return this.TargetEntityId == other.TargetEntityId && this.Kind == other.Kind;
        }

        public override bool Equals(object obj)
        {
            return obj is PropertyKey other && this.Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (this.TargetEntityId.GetHashCode() * 397) ^ (int)this.Kind;
            }
        }
    }
}
