using Cysharp.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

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
            RunSceneLoader.EnsureGameplayLoadedAdditive().Forget();
        }
    }
}
