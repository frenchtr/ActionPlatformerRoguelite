using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Application
{
    [CreateAssetMenu(menuName = "Scriptables/Services/Application Service")]
    public class ApplicationService : ScriptableObject, IApplicationService
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private RunSession runSession;

        public IRunSession RunSession => this.runSession;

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
