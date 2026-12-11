namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Identity of the weapon currently equipped for this run.
    /// </summary>
    public interface IEquippedWeapon
    {
        string Id { get; }

        /// <summary>
        /// True while the equipped weapon is the bow. Melee weapons leave this false.
        /// </summary>
        bool UsesBow { get; }
    }
}
