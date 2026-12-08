using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    /// <summary>
    /// Application-side UI navigation for the offering queue.
    /// Level-ups enqueue for the XP-bar badge; elite/boss enqueue and open immediately when idle.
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
        private ScriptablePlayerService playerService;

        [SerializeField]
        [Tooltip("Enqueue a level-up offering once on Start (badge only). Enable in Run for debug; leave off in Hub.")]
        private bool pushOfferingOnStart;

        private readonly List<OfferingQueueKind> queue = new();
        private ISignalBus bus;
        private bool isOfferingOpen;
        private bool isOpening;
        private OfferingQueueKind? openKind;

        public event Action PendingLevelUpCountChanged;

        public int PendingLevelUpCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < this.queue.Count; i++)
                {
                    if (this.queue[i] == OfferingQueueKind.LevelUp)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool IsOfferingOpen => this.isOfferingOpen;

        private void Awake()
        {
            this.ResolvePlayerExperience();
            this.bus = this.signalBus;
            this.bus?.Subscribe<LevelUpSignal>(this.OnLevelUp);
            this.bus?.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        private void Start()
        {
            this.ResolvePlayerExperience();
            if (this.pushOfferingOnStart)
            {
                this.EnqueueLevelUp();
            }
        }

        private void OnDestroy()
        {
            this.bus?.Unsubscribe<LevelUpSignal>(this.OnLevelUp);
            this.bus?.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
        }

        /// <summary>
        /// Drops all queued offerings and clears the open flag so Hub / next run start clean.
        /// </summary>
        public void ClearForNewRun()
        {
            this.queue.Clear();
            this.isOfferingOpen = false;
            this.openKind = null;
            this.RaisePendingChanged();
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.ClearForNewRun();
        }

        public void NotifyOfferingClosed()
        {
            this.isOfferingOpen = false;
            this.openKind = null;
            this.TryDrainForcedOfferings();
            this.RaisePendingChanged();
        }

        /// <summary>
        /// Leaves the open draft without taking a card. A level-up returns to the front of the
        /// badge queue. Elite and boss rewards are not restored.
        /// </summary>
        public void NotifyOfferingDismissed()
        {
            var restoreLevelUp = this.openKind == OfferingQueueKind.LevelUp;
            this.NotifyOfferingClosed();
            if (!restoreLevelUp)
            {
                return;
            }

            this.queue.Insert(0, OfferingQueueKind.LevelUp);
            this.RaisePendingChanged();
        }

        /// <summary>
        /// Enqueues a level-up draft without opening the overlay.
        /// </summary>
        public void EnqueueLevelUp()
        {
            this.queue.Add(OfferingQueueKind.LevelUp);
            this.RaisePendingChanged();
        }

        /// <summary>
        /// Legacy alias used by context menu / older call sites — level-up enqueue only.
        /// </summary>
        public void EnqueueOffering()
        {
            this.EnqueueLevelUp();
        }

        /// <summary>
        /// Enqueues an elite/boss reward and opens it immediately when the overlay is idle.
        /// </summary>
        public bool EnqueueAndOpen(OfferingQueueKind kind)
        {
            if (kind == OfferingQueueKind.LevelUp)
            {
                this.EnqueueLevelUp();
                return false;
            }

            this.queue.Add(kind);
            if (this.isOfferingOpen)
            {
                return false;
            }

            return this.TryOpenKind(kind);
        }

        public bool TryOpenNextLevelUp()
        {
            this.ClearStaleOfferingOpenFlag();

            if (this.isOfferingOpen)
            {
                return false;
            }

            return this.TryOpenKind(OfferingQueueKind.LevelUp);
        }

        /// <summary>
        /// Heals a stuck open flag left by a failed/self-closed overlay so the badge can retry.
        /// </summary>
        private void ClearStaleOfferingOpenFlag()
        {
            if (!this.isOfferingOpen || this.uiRoot == null || this.uiRoot.Controller == null)
            {
                return;
            }

            if (this.uiRoot.Controller.OverlayCount > 0)
            {
                return;
            }

            this.isOfferingOpen = false;
            this.openKind = null;
        }

        private void OnLevelUp(LevelUpSignal signal)
        {
            this.ResolvePlayerExperience();

            if (this.playerExperience != null
                && !ReferenceEquals(signal.Target, this.playerExperience))
            {
                return;
            }

            this.EnqueueLevelUp();
        }

        private void TryDrainForcedOfferings()
        {
            if (this.isOfferingOpen || this.isOpening || this.uiRoot == null)
            {
                return;
            }

            if (this.TryOpenKind(OfferingQueueKind.Boss))
            {
                return;
            }

            this.TryOpenKind(OfferingQueueKind.Elite);
        }

        private bool TryOpenKind(OfferingQueueKind kind)
        {
            if (this.isOfferingOpen || this.isOpening || this.uiRoot == null)
            {
                return false;
            }

            var index = this.queue.IndexOf(kind);
            if (index < 0)
            {
                return false;
            }

            // An empty draw self-closes during the push and notifies the coordinator
            // before this item leaves the queue. Ignore that nested drain so the same
            // kind is not opened again on the way down.
            this.isOpening = true;
            bool opened;
            try
            {
                opened = this.uiRoot.TryPushQueuedOffering(kind);
            }
            finally
            {
                this.isOpening = false;
            }

            if (!opened)
            {
                // Elite/boss with missing pools or empty draws are dropped.
                // Level-ups stay queued so the XP badge can retry once the host/pool is ready.
                if (kind != OfferingQueueKind.LevelUp)
                {
                    this.queue.RemoveAt(index);
                    this.RaisePendingChanged();
                }

                return false;
            }

            this.queue.RemoveAt(index);
            this.isOfferingOpen = true;
            this.openKind = kind;
            this.RaisePendingChanged();
            return true;
        }

        private void RaisePendingChanged()
        {
            this.PendingLevelUpCountChanged?.Invoke();
        }

        private void ResolvePlayerExperience()
        {
            if (this.playerExperience != null)
            {
                return;
            }

            var health = this.playerService?.Player?.Health;
            if (health != null)
            {
                this.playerExperience = health.GetComponent<ExperienceBehaviour>();
            }
        }
    }
}
