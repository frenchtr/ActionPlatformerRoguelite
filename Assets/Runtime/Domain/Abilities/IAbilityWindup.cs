namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public interface IAbilityWindup
    {
        float Duration { get; }

        void OnEnter(AbilityContext context);

        void OnExit(AbilityContext context);
    }
}
