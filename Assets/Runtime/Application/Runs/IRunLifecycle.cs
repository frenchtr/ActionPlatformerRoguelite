using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Application entry for starting a run and recovering after death.
    /// Implemented by <see cref="RunDriver"/> (bound via <see cref="RunController"/>);
    /// UI and other features should call this instead of loading hub/run scenes directly.
    /// </summary>
    public interface IRunLifecycle
    {
        bool RunActive { get; }

        Task BeginRunAsync(StarterKitDefinition starterKit);

        Task RecoverFromDeathAsync();

        /// <summary>
        /// Leaves the current run and restores the Hub. Does not open the run summary
        /// and does not grant meta currency.
        /// </summary>
        Task ReturnHomeAsync();
    }
}
