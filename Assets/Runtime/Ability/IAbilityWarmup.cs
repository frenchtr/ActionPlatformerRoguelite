namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public interface IAbilityWarmup
    {
        float Duration { get; }

        void OnEnter(AbilityContext context);

        void OnExit(AbilityContext context);
    }
}
