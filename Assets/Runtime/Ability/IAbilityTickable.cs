namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>Optional tick for costs, triggers, and other phase components.</summary>
    public interface IAbilityTickable
    {
        void Tick(float deltaTime);
    }
}
