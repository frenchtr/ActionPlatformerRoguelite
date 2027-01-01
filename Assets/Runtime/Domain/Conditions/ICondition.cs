namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions
{
    public interface ICondition
    {
        string TemplateId { get; }

        IConditionTemplate Template { get; }

        float RemainingDuration { get; set; }

        void OnApplied(ConditionPayload payload);

        void OnTicked(ConditionPayload payload);

        /// <summary>
        /// Timer reached zero. The bank then calls <see cref="OnRemoved"/>.
        /// </summary>
        void OnExpired(ConditionPayload payload);

        /// <summary>
        /// A game effect stripped this condition before it finished.
        /// The bank then calls <see cref="OnRemoved"/>.
        /// </summary>
        void OnDispelled(ConditionPayload payload);

        /// <summary>
        /// Left the bank for any reason: expiry, dispel, or teardown.
        /// </summary>
        void OnRemoved(ConditionPayload payload);
    }
}
