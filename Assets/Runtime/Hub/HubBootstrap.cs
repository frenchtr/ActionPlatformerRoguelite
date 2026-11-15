using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Hub
{
    /// <summary>
    /// Ensures the Gameplay shell (player, UI, RunController) is loaded additively with Hub
    /// so the player can walk into <see cref="BeginRunInteractable"/>.
    /// </summary>
    public sealed class HubBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            SceneManager.SetActiveScene(SceneManager.GetSceneByName("Hub"));
            RunSceneLoader.EnsureGameplayLoadedAdditive();
        }
    }
}
