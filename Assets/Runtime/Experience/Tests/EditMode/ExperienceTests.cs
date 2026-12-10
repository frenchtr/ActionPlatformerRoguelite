using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using ExperienceModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience.Experience;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Experience
{
    public class ExperienceTests
    {
        private sealed class FakeEntity : IHasExperience
        {
            public IExperience Experience { get; set; }
        }

        [Test]
        public void Constructor_StartsAtConfiguredLevelWithZeroCurrent()
        {
            var entity = new FakeEntity();
            using var experience = new ExperienceModel(entity, null, baseRequired: 100f, startingLevel: 2);
            entity.Experience = experience;

            Assert.That(experience.Level, Is.EqualTo(2));
            Assert.That(experience.Current.Value, Is.EqualTo(0f));
            Assert.That(experience.Required.Value, Is.EqualTo(200f));
        }

        [Test]
        public void Gain_BelowRequired_IncreasesCurrentWithoutLeveling()
        {
            var entity = new FakeEntity();
            using var experience = new ExperienceModel(entity, null, baseRequired: 100f);
            entity.Experience = experience;

            experience.Gain(null, 40f);

            Assert.That(experience.Level, Is.EqualTo(1));
            Assert.That(experience.Current.Value, Is.EqualTo(40f));
            Assert.That(((IExperience)experience).GetPercentage(), Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void Gain_PastRequired_LevelsUpAndCarriesRemainder()
        {
            var entity = new FakeEntity();
            using var experience = new ExperienceModel(entity, null, baseRequired: 100f);
            entity.Experience = experience;

            experience.Gain(null, 250f);

            Assert.That(experience.Level, Is.EqualTo(2));
            Assert.That(experience.Current.Value, Is.EqualTo(150f));
            Assert.That(experience.Required.Value, Is.EqualTo(200f));
        }

        [Test]
        public void Gain_LargeAmount_LevelsMultipleTimes()
        {
            var entity = new FakeEntity();
            using var experience = new ExperienceModel(entity, null, baseRequired: 100f);
            entity.Experience = experience;

            // Level 1 needs 100, level 2 needs 200, level 3 needs 300.
            experience.Gain(null, 100f + 200f + 50f);

            Assert.That(experience.Level, Is.EqualTo(3));
            Assert.That(experience.Current.Value, Is.EqualTo(50f));
            Assert.That(experience.Required.Value, Is.EqualTo(300f));
        }

        [Test]
        public void Gain_WithOrigin_PublishesThatPosition()
        {
            var entity = new FakeEntity();
            var bus = new TravisRFrench.Signals.SignalBus();
            using var experience = new ExperienceModel(entity, bus, baseRequired: 100f);
            entity.Experience = experience;
            ExperienceGainedSignal received = null;
            bus.Subscribe<ExperienceGainedSignal>(signal => received = signal);

            var origin = new UnityEngine.Vector3(1f, 2f, 3f);
            experience.Gain(null, 10f, origin);

            Assert.That(received, Is.Not.Null);
            Assert.That(received.Origin.HasValue, Is.True);
            Assert.That(received.Origin.Value, Is.EqualTo(origin));
            Assert.That(received.Amount, Is.EqualTo(10f));
        }

        [Test]
        public void Gain_WithoutOrigin_PublishesNoPosition()
        {
            var entity = new FakeEntity();
            var bus = new TravisRFrench.Signals.SignalBus();
            using var experience = new ExperienceModel(entity, bus, baseRequired: 100f);
            entity.Experience = experience;
            ExperienceGainedSignal received = null;
            bus.Subscribe<ExperienceGainedSignal>(signal => received = signal);

            experience.Gain(null, 10f);

            Assert.That(received.Origin.HasValue, Is.False);
        }

        [Test]
        public void Gain_AppliesXpMultiplier()
        {
            var entity = new FakeEntity();
            using var experience = new ExperienceModel(entity, null, baseRequired: 100f);
            entity.Experience = experience;
            experience.GetXpMultiplier = () => 1.5f;

            experience.Gain(null, 40f);

            Assert.That(experience.Current.Value, Is.EqualTo(60f).Within(0.001f));
        }

        [Test]
        public void Gain_NonPositiveAmount_DoesNothing()
        {
            var entity = new FakeEntity();
            using var experience = new ExperienceModel(entity, null, baseRequired: 100f);
            entity.Experience = experience;

            experience.Gain(null, 0f);
            experience.Gain(null, -10f);

            Assert.That(experience.Level, Is.EqualTo(1));
            Assert.That(experience.Current.Value, Is.EqualTo(0f));
        }

        [Test]
        public void Reset_RestoresStartingLevelAndClearsCurrent()
        {
            var entity = new FakeEntity();
            using var experience = new ExperienceModel(entity, null, baseRequired: 100f, startingLevel: 1);
            entity.Experience = experience;

            experience.Gain(null, 250f);
            experience.Reset();

            Assert.That(experience.Level, Is.EqualTo(1));
            Assert.That(experience.Current.Value, Is.EqualTo(0f));
            Assert.That(experience.Required.Value, Is.EqualTo(100f));
        }
    }
}
