using Cysharp.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Gameplay-scene boot adapter: loads Hub additively when missing.
    /// Player binding is owned by <c>PlayerCharacter</c> → <c>ScriptablePlayerService</c>.
    /// Other systems take their own SerializeField SO / MB refs — do not dig through this type.
    /// </summary>
    [DefaultExecutionOrder(-5000)]
    public sealed class GameplayBootstrap : MonoBehaviour
    {
        [SerializeField]
        private ApplicationService applicationService;

        private void Awake()
        {
            // Ensure ApplicationService is alive via ApplicationManager SEP; no port digging.
            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            RunSceneLoader.EnsureHubLoadedAdditive().Forget();
        }
    }
}
