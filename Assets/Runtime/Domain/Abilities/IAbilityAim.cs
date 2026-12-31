namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public interface IAbilityAim
    {
        void TickPreview(AbilityContext context, float deltaTime);

        void Commit(AbilityContext context);
    }
}
