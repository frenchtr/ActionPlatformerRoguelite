namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>Optional tick for costs, triggers, and other phase components.</summary>
    public interface IAbilityTickable
    {
        void Tick(float deltaTime);
    }
}
