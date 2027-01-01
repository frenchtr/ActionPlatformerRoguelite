namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Lets the Ability HUD look up the equipped signature ability, including its icon.
    /// </summary>
    public interface IHasEquippedAbility
    {
        string EquippedAbilityId { get; }
    }
}
