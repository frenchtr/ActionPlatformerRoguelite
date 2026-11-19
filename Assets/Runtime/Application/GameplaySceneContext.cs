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
    /// <summary>
    /// Run-scoped composition root on the persistent Gameplay scene.
    /// Consumers prefer SerializeField wiring; fall back to <see cref="TryGet"/> instead of scene searches.
    /// </summary>
    [DefaultExecutionOrder(-5000)]
    public sealed class GameplaySceneContext : MonoBehaviour
    {
        private static GameplaySceneContext instance;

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

        public static GameplaySceneContext Instance => instance;

        public IApplicationService Application =>
            this.applicationService != null
                ? this.applicationService
                : ApplicationManager.Instance?.Service;

        public ISignalBus SignalBus => this.Application?.SignalBus;

        public IRunSession RunSession => this.Application?.RunSession;

        public IMetaProgressionService MetaProgression => this.Application?.MetaProgression;

        public IGoldWallet GoldWallet => this.RunMetaBootstrap != null
            ? this.RunMetaBootstrap.GoldWallet
            : null;

        public RunController RunController => this.runController;

        public IRunLifecycle RunLifecycle => this.runController;

        public RunMetaBootstrap RunMetaBootstrap => this.runMetaBootstrap;

        public RunEndTrackerBehaviour RunEndTracker => this.runEndTracker;

        public UIRoot UIRoot => this.uiRoot;

        public IUIService UIService => this.uiService;

        public HealthBehaviour PlayerHealth => this.playerHealth;

        public OfferingHostBehaviour OfferingHost => this.offeringHost;

        public Transform PlayerRoot => this.playerRoot;

        public static bool TryGet(out GameplaySceneContext context)
        {
            context = instance;
            if (context != null)
            {
                return true;
            }

            context = Object.FindAnyObjectByType<GameplaySceneContext>(FindObjectsInactive.Include);
            return context != null;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Debug.LogWarning(
                    "[GameplaySceneContext] Duplicate context destroyed; keep one on the Gameplay scene.",
                    this);
                Destroy(this);
                return;
            }

            instance = this;
            this.ResolveMissingReferences();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        /// <summary>
        /// Fills unassigned SerializeFields once. Prefer inspector wiring; discovery is the root's job only.
        /// </summary>
        public void ResolveMissingReferences()
        {
            if (this.applicationService == null)
            {
                this.applicationService = ApplicationManager.Instance?.Service;
            }

            if (this.runController == null)
            {
                this.runController = Object.FindAnyObjectByType<RunController>(FindObjectsInactive.Include);
            }

            if (this.runMetaBootstrap == null)
            {
                this.runMetaBootstrap = Object.FindAnyObjectByType<RunMetaBootstrap>(FindObjectsInactive.Include);
            }

            if (this.runEndTracker == null)
            {
                this.runEndTracker = Object.FindAnyObjectByType<RunEndTrackerBehaviour>(FindObjectsInactive.Include);
            }

            if (this.uiRoot == null)
            {
                this.uiRoot = Object.FindAnyObjectByType<UIRoot>(FindObjectsInactive.Include);
            }

            if (this.uiService == null && this.uiRoot != null)
            {
                // UIService is a ScriptableObject bound by UIRoot; leave null unless serialized.
            }

            if (this.playerHealth == null)
            {
                this.playerHealth = Object.FindAnyObjectByType<HealthBehaviour>(FindObjectsInactive.Include);
            }

            if (this.offeringHost == null)
            {
                this.offeringHost = Object.FindAnyObjectByType<OfferingHostBehaviour>(FindObjectsInactive.Include);
            }

            if (this.playerRoot == null && this.playerHealth != null)
            {
                this.playerRoot = this.playerHealth.transform;
            }
        }
    }
}
