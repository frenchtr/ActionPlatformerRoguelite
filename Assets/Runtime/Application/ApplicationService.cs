using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.Signals;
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

        [SerializeField]
        private MetaProgressionService metaProgression;

        [SerializeField]
        private UIService uiService;

        private IGoldWallet boundGoldWallet;
        private IRunLifecycle boundRunLifecycle;
        private Transform boundPlayerRoot;
        private HealthBehaviour boundPlayerHealth;
        private OfferingHostBehaviour boundOfferingHost;

        public IRunSession RunSession => this.runSession;

        public IMetaProgressionService MetaProgression => this.metaProgression;

        public ISignalBus SignalBus => this.signalBus;

        public IUIService UIService => this.uiService;

        public IGoldWallet GoldWallet => this.boundGoldWallet;

        public IRunLifecycle RunLifecycle => this.boundRunLifecycle;

        public Transform PlayerRoot => this.boundPlayerRoot;

        public HealthBehaviour PlayerHealth => this.boundPlayerHealth;

        public OfferingHostBehaviour OfferingHost => this.boundOfferingHost;

        public void Initialize()
        {
            this.signalBus?.Initialize();
            this.metaProgression?.Initialize();
        }

        public void Dispose()
        {
            this.boundGoldWallet = null;
            this.boundRunLifecycle = null;
            this.boundPlayerRoot = null;
            this.boundPlayerHealth = null;
            this.boundOfferingHost = null;
            this.metaProgression?.Dispose();
            this.signalBus?.Dispose();
        }

        public void BindGoldWallet(IGoldWallet wallet)
        {
            this.boundGoldWallet = wallet;
        }

        public void BindRunLifecycle(IRunLifecycle runLifecycle)
        {
            this.boundRunLifecycle = runLifecycle;
        }

        public void BindPlayer(
            Transform playerRoot,
            HealthBehaviour playerHealth,
            OfferingHostBehaviour offeringHost)
        {
            this.boundPlayerRoot = playerRoot;
            this.boundPlayerHealth = playerHealth;
            this.boundOfferingHost = offeringHost;
        }
    }
}
