namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Combat
{
    /// <summary>
    /// Damage source that can shatter an <see cref="IBreakableGuard"/> on hit.
    /// </summary>
    public interface IGuardBreakSource
    {
        bool BreaksGuard { get; }
    }
}
