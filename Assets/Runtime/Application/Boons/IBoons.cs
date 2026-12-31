using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Boons
{
    /// <summary>
    /// Boons owner. Clears the run build on a new Run.
    /// </summary>
    public interface IBoons
    {
        void ResetForNewRun();

        void ClearBuild(BoonBuildParts parts);
    }
}
