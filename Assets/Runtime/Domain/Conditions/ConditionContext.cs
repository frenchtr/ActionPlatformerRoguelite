namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    /// <summary>
    /// Input for condition callbacks.
    /// </summary>
    public readonly struct ConditionContext
    {
        public ConditionContext(IConditionBank subject, float deltaTime = 0f)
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
