namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    /// <summary>
    /// External veto for starting a cast. Absent means the cast is not suppressed.
    /// </summary>
    public interface IAbilitySuppression
    {
        bool IsSuppressed { get; }
    }
}
