using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Pure finite-wave encounter state: spawn → await clear → next → cleared.
    /// </summary>
    public sealed class WaveEncounterState
    {
        private readonly WaveDefinition[] waves;
        private int waveIndex = -1;
        private int aliveCount;
        private float delayRemaining;
        private bool waitingToSpawn;
        private bool cleared;

        public WaveEncounterState(WaveDefinition[] waves)
        {
            if (waves == null || waves.Length == 0)
            {
                throw new ArgumentException("At least one wave is required.", nameof(waves));
            }

            this.waves = waves;
        }

        public int WaveIndex => this.waveIndex;
        public int AliveCount => this.aliveCount;
        public bool IsCleared => this.cleared;
        public bool IsWaitingToSpawn => this.waitingToSpawn;
        public bool HasMoreWaves => this.waveIndex + 1 < this.waves.Length;

        public void Start()
        {
            this.waveIndex = -1;
            this.aliveCount = 0;
            this.cleared = false;
            this.BeginNextWaveOrClear();
        }

        public void Tick(float deltaTime)
        {
            if (this.cleared || !this.waitingToSpawn)
            {
                return;
            }

            this.delayRemaining -= deltaTime;
            if (this.delayRemaining > 0f)
            {
                return;
            }

            this.waitingToSpawn = false;
        }

        public bool TryConsumeSpawn(out WaveDefinition wave)
        {
            wave = default;
            if (this.cleared || this.waitingToSpawn || this.waveIndex < 0 || this.waveIndex >= this.waves.Length)
            {
                return false;
            }

            if (this.aliveCount > 0)
            {
                return false;
            }

            wave = this.waves[this.waveIndex];
            this.aliveCount = wave.Count;
            return true;
        }

        public void NotifyEnemyDied()
        {
            if (this.cleared || this.aliveCount <= 0)
            {
                return;
            }

            this.aliveCount--;
            if (this.aliveCount > 0)
            {
                return;
            }

            this.BeginNextWaveOrClear();
        }

        private void BeginNextWaveOrClear()
        {
            if (this.waveIndex + 1 >= this.waves.Length)
            {
                this.cleared = true;
                this.waitingToSpawn = false;
                return;
            }

            this.waveIndex++;
            this.aliveCount = 0;
            this.delayRemaining = this.waves[this.waveIndex].DelayBeforeSpawn;
            this.waitingToSpawn = this.delayRemaining > 0f;
            if (!this.waitingToSpawn)
            {
                // Immediate spawn is consumed by TryConsumeSpawn after Tick/Start.
            }
        }
    }
}
