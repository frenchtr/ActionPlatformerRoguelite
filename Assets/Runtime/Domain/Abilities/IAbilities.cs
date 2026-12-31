namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Abilities owner. Query and drive the equipped Ability.
    /// </summary>
    public interface IAbilities
    {
        IAbilityLoadout Loadout { get; }

        IAbilityCooldown Cooldown { get; }
    }
}
