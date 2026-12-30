namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Ability
{
    public interface IAbilityAim
    {
        void TickPreview(AbilityContext context, float deltaTime);

        void Commit(AbilityContext context);
    }
}
