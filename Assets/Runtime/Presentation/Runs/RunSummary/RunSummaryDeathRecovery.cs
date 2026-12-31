using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Runs.RunSummary
{
    /// <summary>
    /// Death return: keep the summary up as cover, recover via <see cref="IRunLifecycle"/>, then dismiss.
    /// </summary>
    public static class RunSummaryDeathRecovery
    {
        public static async Task RecoverUnderCoverAsync(
            IRunLifecycle runLifecycle,
            Action<bool> setReturnInteractable,
            Action dismiss)
        {
            setReturnInteractable?.Invoke(false);
            try
            {
                if (runLifecycle == null)
                {
                    Debug.LogError(
                        "[RunSummaryDeathRecovery] No RunController / IRunLifecycle — death recovery skipped.");
                    return;
                }

                await runLifecycle.RecoverFromDeathAsync();

                // One frame so Cinemachine / KCC settle while the summary still covers the void.
                await Task.Yield();
            }
            finally
            {
                dismiss?.Invoke();
            }
        }
    }
}
