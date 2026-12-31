namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Lets the Ability HUD pick the icon for the active stage of a staged ability.
    /// Zero means the ability has no stages.
    /// </summary>
    public interface IHasAbilityStage
    {
        int AbilityStage { get; }
    }
}
