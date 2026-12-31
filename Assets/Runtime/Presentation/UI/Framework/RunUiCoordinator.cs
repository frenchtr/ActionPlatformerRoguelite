using System;
using TravisRFrench.ActionPlatformerRoguelite.Application;
using TravisRFrench.ActionPlatformerRoguelite.Application.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Health;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// Scene host for <see cref="IOfferings"/>. Level-up signals earn a pending Hand;
    /// queue and open policy live on <see cref="OfferingsService"/>.
    /// </summary>
    public sealed class RunUiCoordinator : RunUiResetReceiver, IOfferings
    {
        [SerializeField]
        private UIRoot uiRoot;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ExperienceBehaviour playerExperience;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        [Tooltip("Earn a level-up Hand once on Start (badge only). Enable in Run for debug; leave off in Hub.")]
        private bool pushOfferingOnStart;

        private readonly OfferingsService offerings = new();
        private ISignalBus bus;

        public event Action PendingLevelUpCountChanged
        {
            add => this.offerings.PendingLevelUpCountChanged += value;
            remove => this.offerings.PendingLevelUpCountChanged -= value;
        }

        public int PendingLevelUpCount => this.offerings.PendingLevelUpCount;

        public bool IsHandOpen => this.offerings.IsHandOpen;

        public bool IsOfferingOpen => this.offerings.IsHandOpen;

        public IOfferings Offerings => this.offerings;

        private void Awake()
        {
            this.ResolvePlayerExperience();
            this.BindWindow();
            this.bus = this.signalBus;
            this.bus?.Subscribe<LevelUpSignal>(this.OnLevelUp);
            this.bus?.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        private void Start()
        {
            this.ResolvePlayerExperience();
            this.BindWindow();
            if (this.pushOfferingOnStart)
            {
                this.EarnHand(OfferingHandKind.LevelUp);
            }
        }

        private void OnDestroy()
        {
            this.bus?.Unsubscribe<LevelUpSignal>(this.OnLevelUp);
            this.bus?.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
        }

        /// <summary>
        /// Drops all pending Hands and clears the open flag so Hub / next run start clean.
        /// </summary>
        public override void ClearForNewRun()
        {
            this.offerings.ClearForNewRun();
        }

        public bool EarnHand(OfferingHandKind kind)
        {
            this.BindWindow();
            return this.offerings.EarnHand(kind);
        }

        public bool OpenNextLevelUp()
        {
            this.BindWindow();
            return this.offerings.OpenNextLevelUp();
        }

        public bool CommitChoice(int index)
        {
            this.BindWindow();
            return this.offerings.CommitChoice(index);
        }

        public bool Reroll(int index)
        {
            this.BindWindow();
            return this.offerings.Reroll(index);
        }

        public void NotifyHandClosed()
        {
            this.BindWindow();
            this.offerings.NotifyHandClosed();
        }

        public void NotifyOfferingClosed()
        {
            this.NotifyHandClosed();
        }

        /// <summary>
        /// Earns a level-up Hand without opening the overlay.
        /// </summary>
        public void EnqueueLevelUp()
        {
            this.EarnHand(OfferingHandKind.LevelUp);
        }

        /// <summary>
        /// Legacy alias used by context menu / older call sites — level-up earn only.
        /// </summary>
        public void EnqueueOffering()
        {
            this.EnqueueLevelUp();
        }

        public bool TryOpenNextLevelUp()
        {
            return this.OpenNextLevelUp();
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.ClearForNewRun();
        }

        private void OnLevelUp(LevelUpSignal signal)
        {
            this.ResolvePlayerExperience();

            if (this.playerExperience != null
                && !ReferenceEquals(signal.Target, this.playerExperience))
            {
                return;
            }

            this.EarnHand(OfferingHandKind.LevelUp);
        }

        private void BindWindow()
        {
            var root = this.ResolveUiRoot();
            if (root != null)
            {
                this.offerings.BindWindow(root);
            }
        }

        private UIRoot ResolveUiRoot()
        {
            if (this.uiRoot != null)
            {
                return this.uiRoot;
            }

            this.uiRoot = this.GetComponent<UIRoot>()
                ?? this.GetComponentInParent<UIRoot>(true);
            return this.uiRoot;
        }

        private void ResolvePlayerExperience()
        {
            if (this.playerExperience != null)
            {
                return;
            }

            var health = VitalsAccess.PlayerHealth(this.playerService);
            if (health != null)
            {
                this.playerExperience = health.GetComponent<ExperienceBehaviour>();
            }
        }
    }
}
