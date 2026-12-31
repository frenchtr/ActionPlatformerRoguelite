using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Boons
{
    /// <summary>
    /// Boons owner. Grant, query, and clear the run build.
    /// </summary>
    public interface IBoons
    {
        void ResetForNewRun();

        void ClearBuild(BoonBuildParts parts);

        bool HasTaken(IBoon boon);
    }
}
