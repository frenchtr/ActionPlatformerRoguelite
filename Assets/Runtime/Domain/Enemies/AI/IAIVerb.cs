namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI
{
    public enum VerbFacingPolicy
    {
        None = 0,
        FacePlayerTarget = 1,
        FaceSupportTarget = 2,
    }

    /// <summary>
    /// Capability seam for AI verb execution. Implemented by <see cref="AIVerbBase"/>
    /// subclasses (both AI behaviour components and <see cref="AbilityVerbAdapter"/>).
    /// </summary>
    public interface IAIVerb
    {
        VerbFacingPolicy FacingPolicy { get; }

        bool IsRunning { get; }

        bool CanActivate { get; }

        bool TryBegin();

        void Cancel();
    }
}
