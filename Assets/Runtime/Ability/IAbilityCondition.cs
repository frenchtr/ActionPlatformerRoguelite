namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>Read-only gate. Must not mutate the world.</summary>
    public interface IAbilityCondition
    {
        bool Evaluate(AbilityContext context);
    }
}
