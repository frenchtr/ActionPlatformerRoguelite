using TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Conditions
{
    public interface ICondition
    {
        string TemplateId { get; }

        IConditionTemplate Template { get; }

        float RemainingDuration { get; set; }

        void OnApplied(EffectContext context);

        void OnTicked(EffectContext context);

        /// <summary>
        /// Timer reached zero. The bank then calls <see cref="OnRemoved"/>.
        /// </summary>
        void OnExpired(EffectContext context);

        /// <summary>
        /// A game effect stripped this condition before it finished.
        /// The bank then calls <see cref="OnRemoved"/>.
        /// </summary>
        void OnDispelled(EffectContext context);

        /// <summary>
        /// Left the bank for any reason: expiry, dispel, or teardown.
        /// </summary>
        void OnRemoved(EffectContext context);
    }
}
