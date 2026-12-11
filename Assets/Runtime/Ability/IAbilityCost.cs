namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>Commits a resource at fire (or on an explicit channel tick).</summary>
    public interface IAbilityCost
    {
        void Commit(AbilityContext context);
    }
}
