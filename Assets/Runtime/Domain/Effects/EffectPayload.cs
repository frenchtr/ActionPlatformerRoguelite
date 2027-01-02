using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Creation payload for one effect. Magnitude defaults to 1 when it is not set.
    /// </summary>
    public readonly struct EffectPayload
    {
        private readonly float magnitude;
        private readonly bool magnitudeIsSet;

        public EffectPayload(
            object subject,
            IEffectSource source,
            GameObject originator)
        {
            this.Subject = subject;
            this.Source = source;
            this.Originator = originator;
            this.magnitude = 1f;
            this.magnitudeIsSet = false;
            this.DeltaTime = 0f;
        }

        public EffectPayload(
            object subject,
            IEffectSource source,
            GameObject originator,
            float magnitude,
            float deltaTime = 0f)
        {
            this.Subject = subject;
            this.Source = source;
            this.Originator = originator;
            this.magnitude = magnitude;
            this.magnitudeIsSet = true;
            this.DeltaTime = deltaTime;
        }

        /// <summary>
        /// Who the effect happens to.
        /// </summary>
        public object Subject { get; }

        /// <summary>
        /// What caused it: a boon, ability, weapon, condition, or GameObject identity.
        /// </summary>
        public IEffectSource Source { get; }

        /// <summary>
        /// The entity that owns the source.
        /// </summary>
        public GameObject Originator { get; }

        /// <summary>
        /// The effect's own value. Defaults to 1.
        /// </summary>
        public float Magnitude => this.magnitudeIsSet ? this.magnitude : 1f;

        /// <summary>
        /// True when a caller supplied a concrete Magnitude, including a boon rank value.
        /// </summary>
        public bool HasMagnitude => this.magnitudeIsSet;

        public float DeltaTime { get; }
    }
}
