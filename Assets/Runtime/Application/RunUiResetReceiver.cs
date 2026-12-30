using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application
{
    /// <summary>
    /// Application port for resetting UI state that belongs to a previous run.
    /// Presentation components implement this hook so the run driver does not
    /// depend on concrete screens or coordinators.
    /// </summary>
    public abstract class RunUiResetReceiver : MonoBehaviour
    {
        public abstract void ClearForNewRun();
    }
}
