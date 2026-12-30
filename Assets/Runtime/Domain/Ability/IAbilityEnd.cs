namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Ability
{
    public interface IAbilityEnd
    {
        void OnEnd(AbilityContext context, bool cancelled);
    }
}
