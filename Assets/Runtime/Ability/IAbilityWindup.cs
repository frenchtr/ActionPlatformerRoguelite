namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public interface IAbilityWindup
    {
        float Duration { get; }

        void OnEnter(AbilityContext context);

        void OnExit(AbilityContext context);
    }
}
