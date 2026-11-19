using Cysharp.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Gameplay-scene adapter: binds run/player ports into <see cref="ApplicationService"/>
    /// and loads Hub additively when missing. Prefer SerializeField wiring; no static Instance.
    /// </summary>
    [DefaultExecutionOrder(-5000)]
    public sealed class GameplayBootstrap : MonoBehaviour
    {
        [Header("Application")]
        [SerializeField]
        private ApplicationService applicationService;

        [Header("Run")]
        [SerializeField]
        private RunController runController;

        [SerializeField]
        private RunMetaBootstrap runMetaBootstrap;

        [SerializeField]
        private RunEndTrackerBehaviour runEndTracker;

        [Header("UI")]
        [SerializeField]
        private UIRoot uiRoot;

        [SerializeField]
        private UIService uiService;

        [Header("Player")]
        [SerializeField]
        private HealthBehaviour playerHealth;

        [SerializeField]
        private OfferingHostBehaviour offeringHost;

        [SerializeField]
        private Transform playerRoot;

        [SerializeField]
        private GoldWalletBehaviour goldWallet;

        public ApplicationService ApplicationService => this.applicationService;

        public RunController RunController => this.runController;

        public RunMetaBootstrap RunMetaBootstrap => this.runMetaBootstrap;

        public RunEndTrackerBehaviour RunEndTracker => this.runEndTracker;

        public UIRoot UIRoot => this.uiRoot;

        public UIService UIService => this.uiService;

        public HealthBehaviour PlayerHealth => this.playerHealth;

        public OfferingHostBehaviour OfferingHost => this.offeringHost;

        public Transform PlayerRoot => this.playerRoot;

        private void Awake()
        {
            this.ResolvePlayerReferences();
            this.BindToApplication();
            RunSceneLoader.EnsureHubLoadedAdditive().Forget();
        }

        private void OnDestroy()
        {
            this.applicationService?.BindPlayer(null, null, null);
        }

        private void ResolvePlayerReferences()
        {
            if (this.playerHealth == null && this.playerRoot != null)
            {
                this.playerHealth = this.playerRoot.GetComponent<HealthBehaviour>()
                    ?? this.playerRoot.GetComponentInChildren<HealthBehaviour>(true);
            }

            if (this.playerRoot == null && this.playerHealth != null)
            {
                this.playerRoot = this.playerHealth.transform;
            }

            if (this.offeringHost == null && this.playerRoot != null)
            {
                this.offeringHost = this.playerRoot.GetComponent<OfferingHostBehaviour>()
                    ?? this.playerRoot.GetComponentInChildren<OfferingHostBehaviour>(true);
            }

            if (this.goldWallet == null && this.playerRoot != null)
            {
                this.goldWallet = this.playerRoot.GetComponent<GoldWalletBehaviour>()
                    ?? this.playerRoot.GetComponentInChildren<GoldWalletBehaviour>(true);
            }
        }

        private void BindToApplication()
        {
            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            if (this.applicationService == null)
            {
                Debug.LogWarning("[GameplayBootstrap] ApplicationService is not assigned.", this);
                return;
            }

            this.applicationService.BindPlayer(this.playerRoot, this.playerHealth, this.offeringHost);

            if (this.goldWallet != null)
            {
                this.goldWallet.BindToApplication();
            }

            if (this.runController != null)
            {
                this.applicationService.BindRunLifecycle(this.runController);
            }
        }
    }
}
