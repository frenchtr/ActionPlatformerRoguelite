using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Source marker for the new effect payload. Wraps a boon, ability, weapon,
    /// or condition without changing those types or the old payload path.
    /// </summary>
    public readonly struct EffectSource : IEquatable<EffectSource>
    {
        public static readonly EffectSource None = default;

        private EffectSource(object value, EffectSourceKind kind)
        {
            this.Value = value;
            this.Kind = kind;
        }

        /// <summary>
        /// The boon, ability, weapon, or condition that caused the effect.
        /// </summary>
        public object Value { get; }

        public EffectSourceKind Kind { get; }

        public bool HasValue => this.Value != null && this.Kind != EffectSourceKind.None;

        public static EffectSource FromBoon(IBoon boon)
        {
            return boon == null ? None : new EffectSource(boon, EffectSourceKind.Boon);
        }

        public static EffectSource FromAbility(Ability ability)
        {
            return ability == null ? None : new EffectSource(ability, EffectSourceKind.Ability);
        }

        public static EffectSource FromAbility(IAbilityCast ability)
        {
            return ability == null ? None : new EffectSource(ability, EffectSourceKind.Ability);
        }

        public static EffectSource FromWeapon(IEquippedWeapon weapon)
        {
            return weapon == null ? None : new EffectSource(weapon, EffectSourceKind.Weapon);
        }

        public static EffectSource FromCondition(ICondition condition)
        {
            return condition == null ? None : new EffectSource(condition, EffectSourceKind.Condition);
        }

        public bool Equals(EffectSource other)
        {
            return this.Kind == other.Kind && Equals(this.Value, other.Value);
        }

        public override bool Equals(object obj)
        {
            return obj is EffectSource other && this.Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return ((this.Value != null ? this.Value.GetHashCode() : 0) * 397) ^ (int)this.Kind;
            }
        }

        public static bool operator ==(EffectSource left, EffectSource right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(EffectSource left, EffectSource right)
        {
            return !left.Equals(right);
        }
    }
}
