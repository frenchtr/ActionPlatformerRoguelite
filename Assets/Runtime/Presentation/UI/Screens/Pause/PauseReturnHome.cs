using System;
using System.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause
{
    /// <summary>
    /// Keeps the pause screen up as cover, returns the player to the Hub, then dismisses.
    /// </summary>
    public static class PauseReturnHome
    {
        public static async Task ReturnUnderCoverAsync(
            IRunLifecycle runLifecycle,
            Action<bool> setInteractable,
            Action dismiss)
        {
            setInteractable?.Invoke(false);
            try
            {
                if (runLifecycle == null)
                {
                    Debug.LogError(
                        "[PauseReturnHome] No RunController / IRunLifecycle — return home skipped.");
                    return;
                }

                await runLifecycle.ReturnHomeAsync();
                await Task.Yield();
            }
            finally
            {
                dismiss?.Invoke();
            }
        }
    }
}
