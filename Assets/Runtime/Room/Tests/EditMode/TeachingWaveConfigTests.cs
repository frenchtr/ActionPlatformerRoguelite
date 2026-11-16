using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.Tests.EditMode
{
    public class TeachingWaveConfigTests
    {
        [Test]
        public void CreateDefaultWaves_IsSingleSmallFiniteWave()
        {
            var waves = TeachingWaveConfig.CreateDefaultWaves();

            Assert.That(waves, Has.Length.EqualTo(1));
            Assert.That(waves[0].Count, Is.EqualTo(TeachingWaveConfig.EnemyCount));
            Assert.That(waves[0].Count, Is.LessThanOrEqualTo(3));
            Assert.That(waves[0].DelayBeforeSpawn, Is.EqualTo(TeachingWaveConfig.DelayBeforeSpawn));
        }

        [Test]
        public void TeachingWave_ClearsAfterAllEnemiesDie()
        {
            var state = new WaveEncounterState(TeachingWaveConfig.CreateDefaultWaves());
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
