namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    public enum VerbFacingPolicy
    {
        None = 0,
        FacePlayerTarget = 1,
        FaceSupportTarget = 2,
    }

    /// <summary>
    /// Capability seam for AI verb execution. Implemented by both AI behaviour components
    /// and <see cref="AbilityVerbAdapter"/> bridges to player-style ability pipelines.
    /// </summary>
    public interface IAIVerb
    {
        AIVerbTag VerbTag { get; }

        VerbFacingPolicy FacingPolicy { get; }

        bool IsRunning { get; }

        bool CanActivate { get; }

        bool TryBegin();

        void Cancel();
    }
}
