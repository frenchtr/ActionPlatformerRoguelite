namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public interface IAbilityAim
    {
        void TickPreview(AbilityContext context, float deltaTime);

        void Commit(AbilityContext context);
    }
}
