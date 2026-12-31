using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// Wave encounter state: spawn → await clear → next → cleared (or loop when endless).
    /// Each wave is planned when its wait opens, so a later budget change does not rewrite
    /// a wave that is already showing its telegraph.
    /// </summary>
    public sealed class WaveEncounterState
    {
        private readonly int waveCount;
        private readonly Func<int, WaveDefinition> planWave;
        private readonly bool endless;
        private readonly float preSpawnDelay;
        private readonly bool skipOpeningWaveDelay;
        private WaveDefinition openedWave;
        private int waveIndex = -1;
        private int aliveCount;
        private float delayDuration;
        private float delayRemaining;
        private bool waitingToSpawn;
        private bool cleared;
        private int loopsCompleted;

        public WaveEncounterState(
            int waveCount,
            Func<int, WaveDefinition> planWave,
            float preSpawnDelay = 0f,
            bool endless = false,
            bool skipOpeningWaveDelay = false)
        {
            if (waveCount <= 0)
            {
                throw new ArgumentException("At least one wave is required.", nameof(waveCount));
            }

            this.waveCount = waveCount;
            this.planWave = planWave ?? throw new ArgumentNullException(nameof(planWave));
            this.endless = endless;
            this.preSpawnDelay = preSpawnDelay > 0f ? preSpawnDelay : 0f;
            this.skipOpeningWaveDelay = skipOpeningWaveDelay;
        }

        public int WaveIndex => this.waveIndex;
        public int AliveCount => this.aliveCount;
        public bool IsCleared => this.cleared;
        public bool IsWaitingToSpawn => this.waitingToSpawn;
        public bool IsEndless => this.endless;
        public int LoopsCompleted => this.loopsCompleted;
        public bool HasMoreWaves => this.endless || this.waveIndex + 1 < this.waveCount;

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
        public int AbsoluteWaveIndex => (this.loopsCompleted * this.waveCount) + Math.Max(0, this.waveIndex);

        /// <summary>
        /// Cleared waves out of the room total. A finite fight reports from the opening wave
        /// through the last clear. An endless loop and a fight that has not started stay hidden.
        /// </summary>
        public WaveProgress CopyProgress()
        {
            if (this.endless || (this.waveIndex < 0 && !this.cleared))
            {
                return new WaveProgress(0, this.waveCount, 0, this.endless, false);
            }

            var clearedCount = this.cleared ? this.waveCount : this.waveIndex;
            var remaining = this.cleared ? 0 : this.waveCount - clearedCount;
            return new WaveProgress(remaining, this.waveCount, clearedCount, false, true);
        }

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
            if (!this.waitingToSpawn || this.waveIndex < 0 || this.waveIndex >= this.waveCount)
            {
                return false;
            }

            wave = this.openedWave;
            return true;
        }

        public bool TryCopyOpenedWave(out WaveDefinition wave)
        {
            wave = this.openedWave;
            return this.waveIndex >= 0 && this.waveIndex < this.waveCount;
        }

        public bool TryConsumeSpawn(out WaveDefinition wave)
        {
            wave = default;
            if (this.cleared || this.waitingToSpawn || this.aliveCount > 0)
            {
                return false;
            }

            // An empty plan used to set aliveCount to 0 and then consume again forever,
            // so the last wave never spawned and the room never cleared.
            var skipped = 0;
            var guard = this.waveCount + 1;
            while (!this.cleared && !this.waitingToSpawn && this.aliveCount <= 0)
            {
                if (this.waveIndex < 0 || this.waveIndex >= this.waveCount || skipped > guard)
                {
                    return false;
                }

                skipped++;
                var opened = this.openedWave;
                if (opened.Count > 0)
                {
                    wave = opened;
                    this.aliveCount = opened.Count;
                    return true;
                }

                this.BeginNextWaveOrClear();
            }

            return false;
        }

        /// <summary>
        /// The telegraph went away before those enemies existed. Drop them from the
        /// living count so a missing last spawn cannot pin the room.
        /// </summary>
        public void ForgetUnspawned(int unspawned)
        {
            if (this.cleared || unspawned <= 0 || this.aliveCount <= 0)
            {
                return;
            }

            if (unspawned >= this.aliveCount)
            {
                this.aliveCount = 0;
                this.waitingToSpawn = false;
                this.BeginNextWaveOrClear();
                return;
            }

            this.aliveCount -= unspawned;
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

        /// <summary>
        /// Debug helper: end the encounter immediately, including an endless loop.
        /// </summary>
        public void ForceClear()
        {
            this.aliveCount = 0;
            this.waitingToSpawn = false;
            this.delayRemaining = 0f;
            this.cleared = true;
        }

        private void BeginNextWaveOrClear()
        {
            if (this.waveIndex + 1 >= this.waveCount)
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
            this.openedWave = this.planWave(this.waveIndex);
            var delay = this.preSpawnDelay;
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
