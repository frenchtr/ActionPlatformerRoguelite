namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public interface IAbilityEnd
    {
        void OnEnd(AbilityContext context, bool cancelled);
    }
}
