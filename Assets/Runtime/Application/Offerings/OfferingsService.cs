using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Application.Offerings
{
    /// <summary>
    /// Owns the Pending Offering queue and open policy. UI shows the window; this
    /// service decides when a Hand may open.
    /// </summary>
    public sealed class OfferingsService : IOfferings
    {
        private readonly List<OfferingHandKind> queue = new();
        private IOfferingWindow window;
        private bool isHandOpen;
        private bool isOpening;
        private OfferingHandKind? openKind;

        public event Action PendingLevelUpCountChanged;

        public int PendingLevelUpCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < this.queue.Count; i++)
                {
                    if (this.queue[i] == OfferingHandKind.LevelUp)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool IsHandOpen => this.isHandOpen;

        public void BindWindow(IOfferingWindow window)
        {
            this.window = window;
        }

        public bool EarnHand(OfferingHandKind kind)
        {
            if (kind == OfferingHandKind.LevelUp)
            {
                this.queue.Add(OfferingHandKind.LevelUp);
                this.RaisePendingChanged();
                return false;
            }

            this.queue.Add(kind);
            if (this.isHandOpen)
            {
                return false;
            }

            return this.TryOpenKind(kind);
        }

        public bool OpenNextLevelUp()
        {
            this.ClearStaleOpenFlag();

            if (this.isHandOpen)
            {
                return false;
            }

            return this.TryOpenKind(OfferingHandKind.LevelUp);
        }

        public bool CommitChoice(int index)
        {
            return this.window != null && this.window.TryCommitChoice(index);
        }

        public bool Reroll(int index)
        {
            return this.window != null && this.window.TryReroll(index);
        }

        public void NotifyHandClosed()
        {
            this.SpendOpenLevelUp();
            this.isHandOpen = false;
            this.openKind = null;
            this.TryDrainForcedHands();
            this.RaisePendingChanged();
        }

        public void ClearForNewRun()
        {
            this.queue.Clear();
            this.isHandOpen = false;
            this.openKind = null;
            this.RaisePendingChanged();
        }

        /// <summary>
        /// A level-up stays on the badge until the player takes a card. Closing the overlay
        /// is that choice. An empty draw never sets <see cref="openKind"/>, so it does not spend.
        /// </summary>
        private void SpendOpenLevelUp()
        {
            if (this.openKind != OfferingHandKind.LevelUp)
            {
                return;
            }

            var index = this.queue.IndexOf(OfferingHandKind.LevelUp);
            if (index < 0)
            {
                return;
            }

            this.queue.RemoveAt(index);
        }

        /// <summary>
        /// Heals a stuck open flag left by a failed or self-closed window so the badge can retry.
        /// </summary>
        private void ClearStaleOpenFlag()
        {
            if (!this.isHandOpen || this.window == null)
            {
                return;
            }

            if (this.window.IsOfferingWindowOpen || !this.window.CanOpenOfferingWindow)
            {
                return;
            }

            this.isHandOpen = false;
            this.openKind = null;
        }

        private void TryDrainForcedHands()
        {
            if (this.isHandOpen || this.isOpening || this.window == null)
            {
                return;
            }

            if (this.TryOpenKind(OfferingHandKind.Boss))
            {
                return;
            }

            if (this.TryOpenKind(OfferingHandKind.Elite))
            {
                return;
            }

            this.TryOpenKind(OfferingHandKind.Horde);
        }

        private bool TryOpenKind(OfferingHandKind kind)
        {
            if (this.isHandOpen || this.isOpening || this.window == null)
            {
                return false;
            }

            if (!this.window.CanOpenOfferingWindow)
            {
                return false;
            }

            var index = this.queue.IndexOf(kind);
            if (index < 0)
            {
                return false;
            }

            // An empty draw self-closes during the show and notifies Offerings
            // before this item leaves the queue. Ignore that nested drain so the same
            // kind is not opened again on the way down.
            this.isOpening = true;
            bool opened;
            try
            {
                opened = this.window.TryShowHand(kind);
            }
            finally
            {
                this.isOpening = false;
            }

            if (!opened)
            {
                // Horde/Elite/Boss with missing pools or empty draws are dropped.
                // Level-ups stay queued so the XP badge can retry once the host/pool is ready.
                if (kind != OfferingHandKind.LevelUp)
                {
                    this.queue.RemoveAt(index);
                    this.RaisePendingChanged();
                }

                return false;
            }

            // Level-ups stay queued until the player takes a card. Horde, Elite, and Boss leave
            // the queue when their window opens.
            if (kind != OfferingHandKind.LevelUp)
            {
                this.queue.RemoveAt(index);
            }

            this.isHandOpen = true;
            this.openKind = kind;
            this.RaisePendingChanged();
            return true;
        }

        private void RaisePendingChanged()
        {
            this.PendingLevelUpCountChanged?.Invoke();
        }
    }
}
