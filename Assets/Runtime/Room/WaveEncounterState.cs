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
        private readonly bool useUniformPreSpawnDelay;
        private readonly float uniformPreSpawnDelay;
        private readonly bool skipOpeningWaveDelay;
        private int waveIndex = -1;
        private int aliveCount;
        private float delayDuration;
        private float delayRemaining;
        private bool waitingToSpawn;
        private bool cleared;
        private int loopsCompleted;

        public WaveEncounterState(
            WaveDefinition[] waves,
            bool endless = false,
            float? uniformPreSpawnDelay = null,
            bool skipOpeningWaveDelay = false)
        {
            if (waves == null || waves.Length == 0)
            {
                throw new ArgumentException("At least one wave is required.", nameof(waves));
            }

            this.waves = waves;
            this.endless = endless;
            this.useUniformPreSpawnDelay = uniformPreSpawnDelay.HasValue;
            this.uniformPreSpawnDelay = uniformPreSpawnDelay.HasValue
                ? Math.Max(0f, uniformPreSpawnDelay.Value)
                : 0f;
            this.skipOpeningWaveDelay = skipOpeningWaveDelay;
        }

        public int WaveIndex => this.waveIndex;
        public int AliveCount => this.aliveCount;
        public bool IsCleared => this.cleared;
        public bool IsWaitingToSpawn => this.waitingToSpawn;
        public bool IsEndless => this.endless;
        public int LoopsCompleted => this.loopsCompleted;
        public bool HasMoreWaves => this.endless || this.waveIndex + 1 < this.waves.Length;

        /// <summary>
        /// 0 when a pre-spawn wait begins, 1 when that wait has elapsed.
        /// </summary>
        public float PreSpawnProgress
        {
            get
            {
                if (!this.waitingToSpawn || this.delayDuration <= 0f)
                {
                    return 1f;
                }

                var progress = 1f - (this.delayRemaining / this.delayDuration);
                if (progress < 0f)
                {
                    return 0f;
                }

                if (progress > 1f)
                {
                    return 1f;
                }

                return progress;
            }
        }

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

            this.delayRemaining = 0f;
            this.waitingToSpawn = false;
        }

        public bool TryPeekPendingWave(out WaveDefinition wave)
        {
            wave = default;
            if (!this.waitingToSpawn || this.waveIndex < 0 || this.waveIndex >= this.waves.Length)
            {
                return false;
            }

            wave = this.waves[this.waveIndex];
            return true;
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

        /// <summary>
        /// The wave spawned fewer enemies than it asked for. The room only occupies part of its
        /// spawn points, so deaths clear against the number that actually spawned. Zero is ignored
        /// so a failed spawn does not immediately ask for the same wave again.
        /// </summary>
        public void NoteSpawned(int spawned)
        {
            if (this.cleared || spawned <= 0)
            {
                return;
            }

            this.aliveCount = spawned;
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
            var delay = this.useUniformPreSpawnDelay
                ? this.uniformPreSpawnDelay
                : this.waves[this.waveIndex].DelayBeforeSpawn;
            // The opening wave is already in the room. Later waves, including wave 0
            // of an endless loop, keep the warning.
            if (this.skipOpeningWaveDelay && this.loopsCompleted == 0 && this.waveIndex == 0)
            {
                delay = 0f;
            }

            this.delayDuration = delay;
            this.delayRemaining = delay;
            this.waitingToSpawn = delay > 0f;
        }
    }
}
