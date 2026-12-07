using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.Tests.EditMode
{
    public class WaveEncounterStateTests
    {
        [Test]
        public void Start_ThenConsume_SpawnsFirstWave()
        {
            var state = new WaveEncounterState(new[]
            {
                new WaveDefinition { Count = 3, DelayBeforeSpawn = 0f },
            });

            state.Start();
            Assert.That(state.TryConsumeSpawn(out var wave), Is.True);
            Assert.That(wave.Count, Is.EqualTo(3));
            Assert.That(state.AliveCount, Is.EqualTo(3));
            Assert.That(state.WaveIndex, Is.EqualTo(0));
        }

        [Test]
        public void UniformDelay_ReplacesPerWaveDelay_AndReportsProgress()
        {
            var state = new WaveEncounterState(
                new[]
                {
                    new WaveDefinition { Count = 2, DelayBeforeSpawn = 0.5f },
                    new WaveDefinition { Count = 4, DelayBeforeSpawn = 0.1f },
                },
                uniformPreSpawnDelay: SpawnTelegraphTiming.WarningSeconds);

            state.Start();
            Assert.That(state.PreSpawnProgress, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(state.TryPeekPendingWave(out var pending), Is.True);
            Assert.That(pending.Count, Is.EqualTo(2));
            Assert.That(state.TryConsumeSpawn(out _), Is.False);

            state.Tick(SpawnTelegraphTiming.WarningSeconds * 0.5f);
            Assert.That(state.PreSpawnProgress, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(state.TryPeekPendingWave(out _), Is.True);
            Assert.That(state.TryConsumeSpawn(out _), Is.False);

            state.Tick(SpawnTelegraphTiming.WarningSeconds * 0.5f);
            Assert.That(state.PreSpawnProgress, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(state.TryPeekPendingWave(out _), Is.False);
            Assert.That(state.TryConsumeSpawn(out var first), Is.True);
            Assert.That(first.Count, Is.EqualTo(2));

            state.NotifyEnemyDied();
            state.NotifyEnemyDied();
            Assert.That(state.WaveIndex, Is.EqualTo(1));
            Assert.That(state.IsWaitingToSpawn, Is.True);
            Assert.That(state.PreSpawnProgress, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(state.TryPeekPendingWave(out var secondPending), Is.True);
            Assert.That(secondPending.Count, Is.EqualTo(4));

            state.Tick(SpawnTelegraphTiming.WarningSeconds);
            Assert.That(state.TryConsumeSpawn(out var second), Is.True);
            Assert.That(second.Count, Is.EqualTo(4));
        }

        [Test]
        public void UniformDelay_Zero_SpawnsOnTheFirstTick()
        {
            var state = new WaveEncounterState(
                new[]
                {
                    new WaveDefinition { Count = 1, DelayBeforeSpawn = 1f },
                },
                uniformPreSpawnDelay: 0f);

            state.Start();
            Assert.That(state.IsWaitingToSpawn, Is.False);
            Assert.That(state.PreSpawnProgress, Is.EqualTo(1f).Within(0.0001f));
            Assert.That(state.TryPeekPendingWave(out _), Is.False);
            Assert.That(state.TryConsumeSpawn(out var wave), Is.True);
            Assert.That(wave.Count, Is.EqualTo(1));
        }

        [Test]
        public void OpeningWave_SkipsUniformDelay_LaterWavesWait()
        {
            var state = new WaveEncounterState(
                new[]
                {
                    new WaveDefinition { Count = 1, DelayBeforeSpawn = 0.5f },
                    new WaveDefinition { Count = 3, DelayBeforeSpawn = 1f },
                },
                uniformPreSpawnDelay: SpawnTelegraphTiming.WarningSeconds,
                skipOpeningWaveDelay: true);

            state.Start();
            Assert.That(state.IsWaitingToSpawn, Is.False);
            Assert.That(state.TryConsumeSpawn(out var first), Is.True);
            Assert.That(first.Count, Is.EqualTo(1));

            state.NotifyEnemyDied();
            Assert.That(state.WaveIndex, Is.EqualTo(1));
            Assert.That(state.IsWaitingToSpawn, Is.True);
            Assert.That(state.TryConsumeSpawn(out _), Is.False);

            state.Tick(SpawnTelegraphTiming.WarningSeconds);
            Assert.That(state.TryConsumeSpawn(out var second), Is.True);
            Assert.That(second.Count, Is.EqualTo(3));
        }

        [Test]
        public void EndlessLoop_TelegraphsTheFirstWaveAgain()
        {
            var state = new WaveEncounterState(
                new[]
                {
                    new WaveDefinition { Count = 1, DelayBeforeSpawn = 0.5f },
                },
                endless: true,
                uniformPreSpawnDelay: SpawnTelegraphTiming.WarningSeconds,
                skipOpeningWaveDelay: true);

            state.Start();
            Assert.That(state.TryConsumeSpawn(out _), Is.True);
            state.NotifyEnemyDied();
            Assert.That(state.LoopsCompleted, Is.EqualTo(1));
            Assert.That(state.WaveIndex, Is.EqualTo(0));
            Assert.That(state.IsWaitingToSpawn, Is.True);
            Assert.That(state.TryConsumeSpawn(out _), Is.False);
        }

        [Test]
        public void Delay_BlocksSpawnUntilElapsed()
        {
            var state = new WaveEncounterState(new[]
            {
                new WaveDefinition { Count = 2, DelayBeforeSpawn = 1f },
            });

            state.Start();
            Assert.That(state.IsWaitingToSpawn, Is.True);
            Assert.That(state.TryConsumeSpawn(out _), Is.False);

            state.Tick(0.5f);
            Assert.That(state.TryConsumeSpawn(out _), Is.False);

            state.Tick(0.6f);
            Assert.That(state.TryConsumeSpawn(out var wave), Is.True);
            Assert.That(wave.Count, Is.EqualTo(2));
        }

        [Test]
        public void ClearingWave_AdvancesToNextThenClears()
        {
            var state = new WaveEncounterState(new[]
            {
                new WaveDefinition { Count = 2, DelayBeforeSpawn = 0f },
                new WaveDefinition { Count = 1, DelayBeforeSpawn = 0f },
            });

            state.Start();
            Assert.That(state.TryConsumeSpawn(out _), Is.True);

            state.NotifyEnemyDied();
            Assert.That(state.IsCleared, Is.False);
            state.NotifyEnemyDied();

            Assert.That(state.WaveIndex, Is.EqualTo(1));
            Assert.That(state.TryConsumeSpawn(out var wave), Is.True);
            Assert.That(wave.Count, Is.EqualTo(1));

            state.NotifyEnemyDied();
            Assert.That(state.IsCleared, Is.True);
            Assert.That(state.TryConsumeSpawn(out _), Is.False);
        }

        [Test]
        public void NoteSpawned_LowersAliveCount_SoTheWaveCanClear()
        {
            var state = new WaveEncounterState(new[]
            {
                new WaveDefinition { Count = 3, DelayBeforeSpawn = 0f },
            });

            state.Start();
            Assert.That(state.TryConsumeSpawn(out _), Is.True);
            Assert.That(state.AliveCount, Is.EqualTo(3));

            state.NoteSpawned(0);
            Assert.That(state.AliveCount, Is.EqualTo(3));

            state.NoteSpawned(1);
            Assert.That(state.AliveCount, Is.EqualTo(1));

            state.NotifyEnemyDied();
            Assert.That(state.IsCleared, Is.True);
        }

        [Test]
        public void SingleWave_ClearsAfterLastDeath()
        {
            var state = new WaveEncounterState(new[]
            {
                new WaveDefinition { Count = 1, DelayBeforeSpawn = 0f },
            });

            state.Start();
            state.TryConsumeSpawn(out _);
            state.NotifyEnemyDied();

            Assert.That(state.IsCleared, Is.True);
        }

        [Test]
        public void ForceAdvanceWave_SkipsRemainingAliveAndAdvances()
        {
            var state = new WaveEncounterState(new[]
            {
                new WaveDefinition { Count = 3, DelayBeforeSpawn = 0f },
                new WaveDefinition { Count = 1, DelayBeforeSpawn = 0f },
            });

            state.Start();
            Assert.That(state.TryConsumeSpawn(out _), Is.True);
            Assert.That(state.AliveCount, Is.EqualTo(3));

            state.ForceAdvanceWave();

            Assert.That(state.IsCleared, Is.False);
            Assert.That(state.WaveIndex, Is.EqualTo(1));
            Assert.That(state.TryConsumeSpawn(out var wave), Is.True);
            Assert.That(wave.Count, Is.EqualTo(1));
        }

        [Test]
        public void Endless_LoopsInsteadOfClearing()
        {
            var state = new WaveEncounterState(
                new[]
                {
                    new WaveDefinition { Count = 1, DelayBeforeSpawn = 0f },
                    new WaveDefinition { Count = 2, DelayBeforeSpawn = 0f },
                },
                endless: true);

            state.Start();
            Assert.That(state.TryConsumeSpawn(out var first), Is.True);
            Assert.That(first.Count, Is.EqualTo(1));
            state.NotifyEnemyDied();

            Assert.That(state.IsCleared, Is.False);
            Assert.That(state.TryConsumeSpawn(out var second), Is.True);
            Assert.That(second.Count, Is.EqualTo(2));
            state.NotifyEnemyDied();
            state.NotifyEnemyDied();

            Assert.That(state.IsCleared, Is.False);
            Assert.That(state.LoopsCompleted, Is.EqualTo(1));
            Assert.That(state.WaveIndex, Is.EqualTo(0));
            Assert.That(state.AbsoluteWaveIndex, Is.EqualTo(2));
            Assert.That(state.TryConsumeSpawn(out var looped), Is.True);
            Assert.That(looped.Count, Is.EqualTo(1));
        }
    }
}
