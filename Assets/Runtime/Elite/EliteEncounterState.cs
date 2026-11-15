using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite
{
    /// <summary>
    /// Tracks living elite + escort count until the encounter is cleared.
    /// </summary>
    public sealed class EliteEncounterState
    {
        private int aliveCount;
        private bool started;
        private bool cleared;

        public int AliveCount => this.aliveCount;

        public bool IsCleared => this.cleared;

        public bool HasStarted => this.started;

        public void Start(int totalTargets)
        {
            if (totalTargets < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalTargets));
            }

            this.started = true;
            this.cleared = false;
            this.aliveCount = totalTargets;
            if (totalTargets == 0)
            {
                this.cleared = true;
            }
        }

        public void NotifyTargetDied()
        {
            if (!this.started || this.cleared || this.aliveCount <= 0)
            {
                return;
            }

            this.aliveCount--;
            if (this.aliveCount <= 0)
            {
                this.cleared = true;
            }
        }
    }
}
