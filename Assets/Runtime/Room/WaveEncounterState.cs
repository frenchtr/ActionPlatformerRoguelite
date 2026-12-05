using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room
{
    /// <summary>
    /// Wave encounter state: spawn → await clear → next → cleared (or loop when endless).
    /// </summary>
    public sealed class WaveEncounterState
    {
        private readonly WaveDefinition[] waves;
        private readonly bool endless;
        private int waveIndex = -1;
        private int aliveCount;
        private float delayRemaining;
        private bool waitingToSpawn;
        private bool cleared;
        private int loopsCompleted;

        public WaveEncounterState(WaveDefinition[] waves, bool endless = false)
        {
            if (waves == null || waves.Length == 0)
            {
                throw new ArgumentException("At least one wave is required.", nameof(waves));
            }

            this.waves = waves;
            this.endless = endless;
        }

        public int WaveIndex => this.waveIndex;
        public int AliveCount => this.aliveCount;
        public bool IsCleared => this.cleared;
        public bool IsWaitingToSpawn => this.waitingToSpawn;
        public bool IsEndless => this.endless;
        public int LoopsCompleted => this.loopsCompleted;
        public bool HasMoreWaves => this.endless || this.waveIndex + 1 < this.waves.Length;

        /// <summary>Zero-based index across all spawned waves, including endless loops.</summary>
        public int AbsoluteWaveIndex => (this.loopsCompleted * this.waves.Length) + Math.Max(0, this.waveIndex);

        public void Start()
        {
            this.waveIndex = -1;
            this.aliveCount = 0;
            this.cleared = false;
            this.loopsCompleted = 0;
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

        /// <summary>
        /// Debug helper: treat the current wave as cleared and advance (or finish).
        /// </summary>
        public void ForceAdvanceWave()
        {
            if (this.cleared)
            {
                return;
            }

            this.aliveCount = 0;
            this.waitingToSpawn = false;
            this.BeginNextWaveOrClear();
        }

        private void BeginNextWaveOrClear()
        {
            if (this.waveIndex + 1 >= this.waves.Length)
            {
                if (!this.endless)
                {
                    this.cleared = true;
                    this.waitingToSpawn = false;
                    return;
                }

                this.waveIndex = -1;
                this.loopsCompleted++;
            }

            this.waveIndex++;
            this.aliveCount = 0;
            this.delayRemaining = this.waves[this.waveIndex].DelayBeforeSpawn;
            this.waitingToSpawn = this.delayRemaining > 0f;
        }
    }
}
