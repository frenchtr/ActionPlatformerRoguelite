namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// New condition payload. Lives beside <see cref="TravisRFrench.ActionPlatformerRoguelite.Domain.Effects.EffectContext"/>
    /// until callers migrate.
    /// </summary>
    public readonly struct ConditionPayload
    {
        public ConditionPayload(IConditionBank subject, float deltaTime = 0f)
        {
            this.Subject = subject;
            this.DeltaTime = deltaTime;
        }

        /// <summary>
        /// The condition bank the event happens on.
        /// </summary>
        public IConditionBank Subject { get; }

        public float DeltaTime { get; }
    }
}
