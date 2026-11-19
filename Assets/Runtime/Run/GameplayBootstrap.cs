using Cysharp.Threading.Tasks;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// On the Gameplay shell: loads Hub additively when missing.
    /// Play / build entry is Gameplay; Hub never loads Gameplay.
    /// </summary>
    [DefaultExecutionOrder(-4000)]
    public sealed class GameplayBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            RunSceneLoader.EnsureHubLoadedAdditive().Forget();
        }
    }
}
