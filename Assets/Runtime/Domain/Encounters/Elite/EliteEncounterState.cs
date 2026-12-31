using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite
{
    /// <summary>
    /// Tracks the living enemies of the current wave. The encounter clears when the
    /// last wave is empty. A wave that ends with another one waiting does not clear.
    /// </summary>
    public sealed class EliteEncounterState
    {
        private int aliveCount;
        private bool started;
        private bool cleared;

        public int AliveCount => this.aliveCount;

        public bool IsCleared => this.cleared;

        public bool HasStarted => this.started;

        public int WaveIndex { get; private set; }

        public int WaveCount { get; private set; } = 1;

        public bool AwaitingNextWave { get; private set; }

        public void Start(int totalTargets)
        {
            if (totalTargets < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(totalTargets));
            }

            this.StartEncounter(totalTargets > 0 ? 1 : 0, totalTargets);
        }

        public void StartEncounter(int waveCount, int firstWaveAlive)
        {
            if (waveCount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(waveCount));
            }

            if (firstWaveAlive < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(firstWaveAlive));
            }

            this.started = true;
            this.cleared = false;
            this.AwaitingNextWave = false;
            this.WaveCount = waveCount;
            this.WaveIndex = 0;
            this.aliveCount = firstWaveAlive;
            if (this.WaveCount <= 0 || this.aliveCount <= 0)
            {
                this.AdvanceOrClear();
            }
        }

        public void NotifyTargetDied()
        {
            if (!this.started || this.cleared || this.AwaitingNextWave || this.aliveCount <= 0)
            {
                return;
            }

            this.aliveCount--;
            if (this.aliveCount > 0)
            {
                return;
            }

            this.AdvanceOrClear();
        }

        public void BeginNextWave(int alive)
        {
            if (!this.AwaitingNextWave)
            {
                return;
            }

            if (alive < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(alive));
            }

            this.WaveIndex++;
            this.AwaitingNextWave = false;
            this.aliveCount = alive;
            if (this.aliveCount <= 0)
            {
                this.AdvanceOrClear();
            }
        }

        private void AdvanceOrClear()
        {
            if (this.WaveIndex + 1 < this.WaveCount)
            {
                this.AwaitingNextWave = true;
                this.cleared = false;
                return;
            }

            this.AwaitingNextWave = false;
            this.cleared = true;
        }
    }
}
