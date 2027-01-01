using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// New effect payload. Lives beside <see cref="EffectSituation"/> until
    /// callers migrate. Magnitude defaults to 1 when it is not set.
    /// </summary>
    public readonly struct EffectPayload
    {
        private readonly float magnitude;
        private readonly bool magnitudeIsSet;

        public EffectPayload(
            object subject,
            EffectSource source,
            GameObject originator,
            float magnitude = 1f,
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
        /// What caused it: a boon, ability, weapon, or condition.
        /// </summary>
        public EffectSource Source { get; }

        /// <summary>
        /// The entity that owns the source.
        /// </summary>
        public GameObject Originator { get; }

        /// <summary>
        /// The effect's own value. Defaults to 1.
        /// </summary>
        public float Magnitude => this.magnitudeIsSet ? this.magnitude : 1f;

        public float DeltaTime { get; }
    }
}
