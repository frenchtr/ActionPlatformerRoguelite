using TravisRFrench.ActionPlatformerRoguelite.Runtime.Application;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    /// <summary>
    /// Application-side UI navigation for run events (level-up offering queue).
    /// Keeps <see cref="UIRoot"/> as a layer host rather than a domain reactor.
    /// </summary>
    public sealed class RunUiCoordinator : MonoBehaviour
    {
        [SerializeField]
        private UIRoot uiRoot;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ExperienceBehaviour playerExperience;

        [SerializeField]
        [Tooltip("Push the Offering overlay once on Start. Enable in Run; leave off in Hub.")]
        private bool pushOfferingOnStart;

        private ISignalBus bus;
        private int pendingOfferingCount;
        private bool isOfferingOpen;

        private void Awake()
        {
            this.ResolveDependencies();
            this.bus = this.signalBus;
            this.bus?.Subscribe<LevelUpSignal>(this.OnLevelUp);
        }

        private void Start()
        {
            this.ResolveDependencies();
            if (this.pushOfferingOnStart)
            {
                this.EnqueueOffering();
            }
        }

        private void OnDestroy()
        {
            this.bus?.Unsubscribe<LevelUpSignal>(this.OnLevelUp);
        }

        public void NotifyOfferingClosed()
        {
            this.isOfferingOpen = false;
            if (this.pendingOfferingCount > 0)
            {
                this.pendingOfferingCount--;
            }

            this.TryPushOffering();
        }

        public void EnqueueOffering()
        {
            this.pendingOfferingCount++;
            this.TryPushOffering();
        }

        private void OnLevelUp(LevelUpSignal signal)
        {
            this.ResolvePlayerExperience();

            if (this.playerExperience != null
                && !ReferenceEquals(signal.Target, this.playerExperience))
            {
                return;
            }

            this.EnqueueOffering();
        }

        private void TryPushOffering()
        {
            if (this.isOfferingOpen || this.pendingOfferingCount <= 0 || this.uiRoot == null)
            {
                return;
            }

            if (!this.uiRoot.TryPushQueuedOffering())
            {
                return;
            }

            this.isOfferingOpen = true;
        }

        private void ResolveDependencies()
        {
            if (this.uiRoot == null && GameplaySceneContext.TryGet(out var context))
            {
                context.ResolveMissingReferences();
                this.uiRoot = context.UIRoot;
            }

            if (this.signalBus == null && GameplaySceneContext.TryGet(out var ctx))
            {
                this.signalBus = ctx.SignalBus as ScriptableSignalBus;
                this.bus = this.signalBus;
            }

            this.ResolvePlayerExperience();
        }

        private void ResolvePlayerExperience()
        {
            if (this.playerExperience != null)
            {
                return;
            }

            if (GameplaySceneContext.TryGet(out var context))
            {
                context.ResolveMissingReferences();
                var health = context.PlayerHealth;
                if (health != null)
                {
                    this.playerExperience = health.GetComponent<ExperienceBehaviour>();
                }
            }
        }
    }
}
