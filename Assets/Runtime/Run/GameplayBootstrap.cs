using Cysharp.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Run
{
    /// <summary>
    /// Gameplay-scene adapter: holds SerializeField wiring and loads Hub additively when missing.
    /// Player binding is owned by <see cref="PlayerCharacter"/> → <see cref="ScriptablePlayerService"/>.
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
        private ScriptablePlayerService playerService;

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

        public ScriptablePlayerService PlayerService => this.playerService;

        public HealthBehaviour PlayerHealth =>
            this.playerHealth != null ? this.playerHealth : this.playerService?.Player?.Health;

        public OfferingHostBehaviour OfferingHost =>
            this.offeringHost != null ? this.offeringHost : this.playerService?.Player?.OfferingHost;

        public Transform PlayerRoot =>
            this.playerRoot != null ? this.playerRoot : this.playerService?.Player?.Root;

        private void Awake()
        {
            this.ResolvePlayerReferences();
            RunSceneLoader.EnsureHubLoadedAdditive().Forget();
        }

        private void ResolvePlayerReferences()
        {
            var player = this.playerService?.Player;
            if (player != null)
            {
                if (this.playerRoot == null)
                {
                    this.playerRoot = player.Root;
                }

                if (this.playerHealth == null)
                {
                    this.playerHealth = player.Health;
                }

                if (this.offeringHost == null)
                {
                    this.offeringHost = player.OfferingHost;
                }

                if (this.goldWallet == null)
                {
                    this.goldWallet = player.GoldWallet;
                }
            }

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
    }
}
