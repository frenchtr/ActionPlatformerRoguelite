using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Application
{
    [CreateAssetMenu(menuName = "Scriptables/Services/Application Service")]
    public class ApplicationService : ScriptableObject, IApplicationService
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;
        
        public void Initialize()
        {
            this.signalBus.Initialize();
        }

        public void Dispose()
        {
            this.signalBus.Dispose();
        }
    }
}
