using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Room;
using TravisRFrench.ActionPlatformerRoguelite.Content.Room;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Room;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Room.Tests.EditMode
{
    public class TeachingWaveConfigTests
    {
        [Test]
        public void CreateDefaultBudgets_IsSingleSmallFiniteWave()
        {
            var budgets = TeachingWaveConfig.CreateDefaultBudgets();

            Assert.That(budgets, Has.Length.EqualTo(1));
            Assert.That(budgets[0], Is.EqualTo(TeachingWaveConfig.EnemyCount));
            Assert.That(budgets[0], Is.LessThanOrEqualTo(3));
        }

        [Test]
        public void TeachingWave_ClearsAfterAllEnemiesDie()
        {
            var budgets = TeachingWaveConfig.CreateDefaultBudgets();
            var state = new WaveEncounterState(
                budgets.Length,
                index => new WaveDefinition { Count = budgets[index] },
                TeachingWaveConfig.DelayBeforeSpawn);
            state.Start();
            Assert.That(state.TryConsumeSpawn(out _), Is.False);

            state.Tick(TeachingWaveConfig.DelayBeforeSpawn + 0.01f);
            Assert.That(state.TryConsumeSpawn(out var wave), Is.True);
            Assert.That(wave.Count, Is.EqualTo(3));

            state.NotifyEnemyDied();
            state.NotifyEnemyDied();
            Assert.That(state.IsCleared, Is.False);

            state.NotifyEnemyDied();
            Assert.That(state.IsCleared, Is.True);
        }

        [Test]
        public void SceneAndRoomIds_MatchTeachingHorde()
        {
            Assert.That(TeachingWaveConfig.SceneName, Is.EqualTo("TeachingHorde"));
            Assert.That(TeachingWaveConfig.RoomId, Is.EqualTo("TeachingHorde"));
        }
    }
}
