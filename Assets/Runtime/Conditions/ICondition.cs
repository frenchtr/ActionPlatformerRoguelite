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

        void OnExpired(EffectContext context);

        void OnRemoved(EffectContext context);
    }
}
