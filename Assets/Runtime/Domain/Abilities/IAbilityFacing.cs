namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// Side-view facing for aim commits. Character rotation stays identity, so
    /// <see cref="SelfAim"/> cannot read a useful forward.
    /// </summary>
    public interface IAbilityFacing
    {
        int FacingSign { get; }
    }
}
