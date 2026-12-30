namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Ability
{
    public interface IAbilityRecovery
    {
        float Duration { get; }

        void OnEnter(AbilityContext context);

        void OnExit(AbilityContext context);
    }
}
