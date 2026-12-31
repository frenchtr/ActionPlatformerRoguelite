namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public interface IAbilityRecovery
    {
        float Duration { get; }

        void OnEnter(AbilityContext context);

        void OnExit(AbilityContext context);
    }
}
