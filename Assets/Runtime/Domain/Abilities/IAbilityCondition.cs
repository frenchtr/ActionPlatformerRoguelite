namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>Read-only gate. Must not mutate the world.</summary>
    public interface IAbilityCondition
    {
        bool Evaluate(AbilityContext context);
    }
}
