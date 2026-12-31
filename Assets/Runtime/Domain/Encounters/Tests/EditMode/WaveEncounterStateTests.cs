using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class WaveEncounterStateTests
    {
        [Test]
        public void Start_ThenConsume_SpawnsFirstWave()
        {
            var state = State(new[] { 3 });

            state.Start();
            Assert.That(state.TryConsumeSpawn(out var wave), Is.True);
            Assert.That(wave.Count, Is.EqualTo(3));
            Assert.That(state.AliveCount, Is.EqualTo(3));
            Assert.That(state.WaveIndex, Is.EqualTo(0));
        }

        [Test]
        public void UniformDelay_ReportsProgress_AndPlansTheNextWaveWhenItOpens()
        {
            var budgets = new[] { 2, 4 };
            var state = State(budgets, SpawnTelegraphTiming.WarningSeconds);

            state.Start();
            Assert.That(state.PreSpawnProgress, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(state.TryPeekPendingWave(out var pending), Is.True);
            Assert.That(pending.Count, Is.EqualTo(2));
            Assert.That(state.TryConsumeSpawn(out _), Is.False);

            budgets[1] = 1;
            state.Tick(SpawnTelegraphTiming.WarningSeconds * 0.5f);
            Assert.That(state.PreSpawnProgress, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(state.TryPeekPendingWave(out var stillFirst), Is.True);
            Assert.That(stillFirst.Count, Is.EqualTo(2));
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
            Assert.That(secondPending.Count, Is.EqualTo(1));

            state.Tick(SpawnTelegraphTiming.WarningSeconds);
            Assert.That(state.TryConsumeSpawn(out var second), Is.True);
            Assert.That(second.Count, Is.EqualTo(1));
        }

        [Test]
        public void UniformDelay_Zero_SpawnsOnTheFirstTick()
        {
            var state = State(new[] { 1 });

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
            var state = State(
                new[] { 1, 3 },
                SpawnTelegraphTiming.WarningSeconds,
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
            var state = State(
                new[] { 1 },
                SpawnTelegraphTiming.WarningSeconds,
                endless: true,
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
            var state = State(new[] { 2 }, delay: 1f);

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
            var state = State(new[] { 2, 1 });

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
        public void EmptyWave_IsSkipped_SoTheRoomCanClear()
        {
            var state = State(new[] { 1, 0, 1 });

            state.Start();
            Assert.That(state.TryConsumeSpawn(out var first), Is.True);
            Assert.That(first.Count, Is.EqualTo(1));
            state.NotifyEnemyDied();

            Assert.That(state.TryConsumeSpawn(out var third), Is.True);
            Assert.That(third.Count, Is.EqualTo(1));
            Assert.That(state.WaveIndex, Is.EqualTo(2));

            state.NotifyEnemyDied();
            Assert.That(state.IsCleared, Is.True);
        }

        [Test]
        public void ForgetUnspawned_DropsTheMissingLastEnemy_AndClears()
        {
            var state = State(new[] { 2 });

            state.Start();
            Assert.That(state.TryConsumeSpawn(out _), Is.True);
            state.NotifyEnemyDied();
            state.ForgetUnspawned(1);

            Assert.That(state.IsCleared, Is.True);
            Assert.That(state.AliveCount, Is.EqualTo(0));
        }

        [Test]
        public void NoteSpawned_LowersAliveCount_SoTheWaveCanClear()
        {
            var state = State(new[] { 3 });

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
            var state = State(new[] { 1 });

            state.Start();
            state.TryConsumeSpawn(out _);
            state.NotifyEnemyDied();

            Assert.That(state.IsCleared, Is.True);
        }

        [Test]
        public void ForceAdvanceWave_SkipsRemainingAliveAndAdvances()
        {
            var state = State(new[] { 3, 1 });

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
            var state = State(new[] { 1, 2 }, endless: true);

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

        [Test]
        public void ForceClear_EndsAFiniteEncounter_AndFurtherAdvancesDoNothing()
        {
            var state = State(new[] { 3, 1 });

            state.Start();
            Assert.That(state.TryConsumeSpawn(out _), Is.True);
            Assert.That(state.AliveCount, Is.EqualTo(3));

            state.ForceClear();

            Assert.That(state.IsCleared, Is.True);
            Assert.That(state.AliveCount, Is.EqualTo(0));
            Assert.That(state.IsWaitingToSpawn, Is.False);
            Assert.That(state.WaveIndex, Is.EqualTo(0));
            Assert.That(state.TryConsumeSpawn(out _), Is.False);

            state.ForceAdvanceWave();

            Assert.That(state.IsCleared, Is.True);
            Assert.That(state.WaveIndex, Is.EqualTo(0));
        }

        [Test]
        public void ForceClear_EndsAnEndlessEncounter()
        {
            var state = State(new[] { 1, 2 }, endless: true);

            state.Start();
            Assert.That(state.TryConsumeSpawn(out _), Is.True);
            state.NotifyEnemyDied();
            Assert.That(state.TryConsumeSpawn(out _), Is.True);
            state.NotifyEnemyDied();
            state.NotifyEnemyDied();
            Assert.That(state.IsCleared, Is.False);
            Assert.That(state.LoopsCompleted, Is.EqualTo(1));

            state.ForceClear();

            Assert.That(state.IsCleared, Is.True);
            Assert.That(state.AliveCount, Is.EqualTo(0));
            Assert.That(state.IsWaitingToSpawn, Is.False);
            Assert.That(state.LoopsCompleted, Is.EqualTo(1));
            Assert.That(state.TryConsumeSpawn(out _), Is.False);

            state.ForceAdvanceWave();

            Assert.That(state.IsCleared, Is.True);
            Assert.That(state.LoopsCompleted, Is.EqualTo(1));
        }

        [Test]
        public void Progress_OpensAtZeroCompleted_StepsWhenAWaveClears_StaysFullAfterTheLast()
        {
            var state = State(new[] { 1, 1, 1, 1 });

            state.Start();
            var open = state.CopyProgress();
            Assert.That(open.Show, Is.True);
            Assert.That(open.ClearedCount, Is.EqualTo(0));
            Assert.That(open.Total, Is.EqualTo(4));
            Assert.That(open.Fill, Is.EqualTo(0f));

            Assert.That(state.TryConsumeSpawn(out _), Is.True);
            state.NotifyEnemyDied();

            var stepped = state.CopyProgress();
            Assert.That(stepped.Show, Is.True);
            Assert.That(stepped.ClearedCount, Is.EqualTo(1));
            Assert.That(stepped.Total, Is.EqualTo(4));
            Assert.That(stepped.Fill, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(state.IsWaitingToSpawn, Is.False);

            for (var i = 0; i < 3; i++)
            {
                Assert.That(state.TryConsumeSpawn(out _), Is.True);
                state.NotifyEnemyDied();
            }

            var done = state.CopyProgress();
            Assert.That(state.IsCleared, Is.True);
            Assert.That(done.Show, Is.True);
            Assert.That(done.ClearedCount, Is.EqualTo(4));
            Assert.That(done.Fill, Is.EqualTo(1f));
        }

        [Test]
        public void Progress_OneWave_ShowsZeroOfOneUntilThatWaveClears()
        {
            var state = State(new[] { 2 });

            state.Start();
            var open = state.CopyProgress();
            Assert.That(open.Show, Is.True);
            Assert.That(open.ClearedCount, Is.EqualTo(0));
            Assert.That(open.Total, Is.EqualTo(1));

            Assert.That(state.TryConsumeSpawn(out _), Is.True);
            state.NotifyEnemyDied();
            Assert.That(state.CopyProgress().ClearedCount, Is.EqualTo(0));
            state.NotifyEnemyDied();

            Assert.That(state.IsCleared, Is.True);
            var done = state.CopyProgress();
            Assert.That(done.Show, Is.True);
            Assert.That(done.ClearedCount, Is.EqualTo(1));
        }

        [Test]
        public void Progress_Endless_StaysHidden()
        {
            var state = State(new[] { 1 }, endless: true);

            state.Start();
            Assert.That(state.CopyProgress().Show, Is.False);
            Assert.That(state.CopyProgress().Endless, Is.True);

            Assert.That(state.TryConsumeSpawn(out _), Is.True);
            state.NotifyEnemyDied();

            Assert.That(state.IsCleared, Is.False);
            Assert.That(state.CopyProgress().Show, Is.False);
            Assert.That(state.LoopsCompleted, Is.EqualTo(1));
        }

        private static WaveEncounterState State(
            int[] counts,
            float delay = 0f,
            bool endless = false,
            bool skipOpeningWaveDelay = false)
        {
            return new WaveEncounterState(
                counts.Length,
                index => new WaveDefinition { Count = counts[index] },
                delay,
                endless,
                skipOpeningWaveDelay);
        }
    }
}
