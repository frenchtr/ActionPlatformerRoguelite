using System;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// Identifies an animated property on a target for contribution buffering.
    /// <see cref="SubId"/> disambiguates slots such as material indices.
    /// </summary>
    public readonly struct PropertyKey : IEquatable<PropertyKey>
    {
        public PropertyKey(EntityId targetEntityId, AnimatedPropertyKind kind, int subId = 0)
        {
            this.TargetEntityId = targetEntityId;
            this.Kind = kind;
            this.SubId = subId;
        }

        public EntityId TargetEntityId { get; }

        public AnimatedPropertyKind Kind { get; }

        public int SubId { get; }

        public bool Equals(PropertyKey other)
        {
            return this.TargetEntityId == other.TargetEntityId
                   && this.Kind == other.Kind
                   && this.SubId == other.SubId;
        }

        public override bool Equals(object obj)
        {
            return obj is PropertyKey other && this.Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                var hash = this.TargetEntityId.GetHashCode() * 397;
                hash = (hash ^ (int)this.Kind) * 397;
                return hash ^ this.SubId;
            }
        }
    }
}
