namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public interface IAbilityRecovery
    {
        float Duration { get; }

        void OnEnter(AbilityContext context);

        void OnExit(AbilityContext context);
    }
}
