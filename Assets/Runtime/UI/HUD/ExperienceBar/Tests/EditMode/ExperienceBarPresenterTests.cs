using System;
using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.ExperienceBar;
using TravisRFrench.Signals;
using UnityEngine;
using ExperienceModel = TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience.Experience;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.ExperienceBar
{
    public class ExperienceBarPresenterTests
    {
        private readonly List<IDisposable> disposables = new();

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < this.disposables.Count; i++)
            {
                this.disposables[i]?.Dispose();
            }

            this.disposables.Clear();
        }

        [Test]
        public void GainWithoutOrigin_ReservesAndReleasesImmediately()
        {
            var harness = this.Open();

            harness.Experience.Gain(null, 40f);

            Assert.That(harness.View.Reserved, Is.EqualTo(new[] { 0.4f }));
            Assert.That(harness.View.Released, Is.EqualTo(new[] { 0.4f }));
            Assert.That(harness.Flight.Launches, Is.Empty);
        }

        [Test]
        public void GainWithOrigin_ReleasesWhenTheFirstOrbArrives()
        {
            var harness = this.Open();

            harness.Experience.Gain(null, 20f, new Vector3(2f, 1f, 0f));

            Assert.That(harness.View.Reserved, Is.EqualTo(new[] { 0.2f }));
            Assert.That(harness.View.Released, Is.Empty);
            Assert.That(harness.Flight.Launches, Has.Count.EqualTo(1));
            Assert.That(harness.Flight.Launches[0].OrbCount, Is.EqualTo(1));

            harness.Flight.Launches[0].Arrive();

            Assert.That(harness.View.Released, Is.EqualTo(new[] { 0.2f }));
        }

        [Test]
        public void LaterGrant_DoesNotReleaseBeforeTheEarlierOrb()
        {
            var harness = this.Open();

            harness.Experience.Gain(null, 20f, Vector3.right);
            harness.Experience.Gain(null, 20f, Vector3.left);
            harness.Flight.Launches[1].Arrive();

            Assert.That(harness.View.Released, Is.Empty);

            harness.Flight.Launches[0].Arrive();

            Assert.That(harness.View.Released, Is.EqualTo(new[] { 0.2f, 0.4f }));
        }

        [Test]
        public void LevelUp_WaitsForTheOrbBeforeTheCelebration()
        {
            var harness = this.Open();

            harness.Experience.Gain(null, 150f, Vector3.up);

            Assert.That(harness.View.Reserved, Is.EqualTo(new[] { 1f }));
            Assert.That(harness.View.Level, Is.EqualTo(0));
            Assert.That(harness.View.LevelUps, Is.Empty);

            harness.Flight.Launches[0].Arrive();

            Assert.That(harness.View.Level, Is.EqualTo(2));
            Assert.That(harness.View.LevelUps, Is.EqualTo(new[] { 0.25f }));
        }

        [Test]
        public void LevelUpWithoutOrigin_CelebratesImmediately()
        {
            var harness = this.Open();

            harness.Experience.Gain(null, 150f);

            Assert.That(harness.Flight.Launches, Is.Empty);
            Assert.That(harness.View.Level, Is.EqualTo(2));
            Assert.That(harness.View.LevelUps, Is.EqualTo(new[] { 0.25f }));
        }

        [Test]
        public void GainPastTwoLevels_QueuesBothFillsOnArrival()
        {
            var harness = this.Open();

            harness.Experience.Gain(null, 350f, Vector3.up);
            harness.Flight.Launches[0].Arrive();

            Assert.That(harness.View.Level, Is.EqualTo(3));
            Assert.That(harness.View.LevelUps.Count, Is.EqualTo(2));
            Assert.That(harness.View.LevelUps[0], Is.EqualTo(50f / 300f).Within(0.0001f));
            Assert.That(harness.View.LevelUps[1], Is.EqualTo(50f / 300f).Within(0.0001f));
        }

        [Test]
        public void InFlightCap_FoldsTheNextGrantIntoAnExistingOrb()
        {
            var harness = this.Open(maxInFlight: 1);

            harness.Experience.Gain(null, 10f, Vector3.right);
            harness.Experience.Gain(null, 10f, Vector3.left);

            Assert.That(harness.Flight.Launches, Has.Count.EqualTo(1));
            Assert.That(harness.Flight.Emphasized, Is.EqualTo(1));
            Assert.That(harness.View.Released, Is.Empty);

            harness.Flight.Launches[0].Arrive();

            Assert.That(harness.View.Released, Is.EqualTo(new[] { 0.1f, 0.2f }));
        }

        [Test]
        public void RejectedLaunch_ReleasesImmediately()
        {
            var harness = this.Open();
            harness.Flight.Accept = false;

            harness.Experience.Gain(null, 40f, Vector3.one);

            Assert.That(harness.View.Released, Is.EqualTo(new[] { 0.4f }));
        }

        [Test]
        public void GainDuringCelebration_UpdatesTheSettleWithoutReservingBackward()
        {
            var harness = this.Open();
            harness.Experience.Gain(null, 150f);
            harness.View.Reserved.Clear();

            harness.Experience.Gain(null, 10f);

            Assert.That(harness.View.Reserved, Is.Empty);
            Assert.That(harness.View.Released, Is.EqualTo(new[] { 0.3f }));
        }

        [Test]
        public void Reset_DropsInFlightOrbs()
        {
            var harness = this.Open();
            harness.Experience.Gain(null, 40f, Vector3.right);

            harness.Bus.Publish(new ExperienceResetSignal { Target = harness.Entity });
            harness.Flight.Launches[0].Arrive();

            Assert.That(harness.Flight.Cancels, Is.EqualTo(1));
            Assert.That(harness.View.Released, Is.Empty);
            Assert.That(harness.View.LastSet, Is.EqualTo(0f));
        }

        private Harness Open(int maxInFlight = 5)
        {
            var entity = new Entity();
            var bus = new SignalBus();
            var experience = new ExperienceModel(entity, bus, baseRequired: 100f);
            entity.Experience = experience;
            this.disposables.Add(experience);
            var view = new FakeView();
            var flight = new FakeFlight();
            var presenter = new ExperienceBarPresenter(view, bus, entity, flight, maxInFlight);
            presenter.Initialize();
            this.disposables.Add(new DisposeAction(presenter.Dispose));
            return new Harness(entity, experience, bus, view, flight);
        }

        private sealed class Harness
        {
            public Harness(Entity entity, ExperienceModel experience, SignalBus bus, FakeView view, FakeFlight flight)
            {
                this.Entity = entity;
                this.Experience = experience;
                this.Bus = bus;
                this.View = view;
                this.Flight = flight;
            }

            public Entity Entity { get; }
            public ExperienceModel Experience { get; }
            public SignalBus Bus { get; }
            public FakeView View { get; }
            public FakeFlight Flight { get; }
        }

        private sealed class Entity : IHasExperience
        {
            public IExperience Experience { get; set; }
        }

        private sealed class DisposeAction : IDisposable
        {
            private readonly Action dispose;

            public DisposeAction(Action dispose)
            {
                this.dispose = dispose;
            }

            public void Dispose()
            {
                this.dispose?.Invoke();
            }
        }

        private sealed class FakeView : IExperienceBarView
        {
            public List<float> Reserved { get; } = new();
            public List<float> Released { get; } = new();
            public List<float> LevelUps { get; } = new();
            public int Level { get; private set; }
            public float LastSet { get; private set; } = -1f;
            public bool IsCelebratingLevelUp { get; private set; }

            public void ReserveGain(float percentage) => this.Reserved.Add(percentage);

            public void ReleaseFill(float percentage) => this.Released.Add(percentage);

            public void AnimateTo(float percentage)
            {
                this.Reserved.Add(percentage);
                this.Released.Add(percentage);
            }

            public void AnimateLevelUp(float settlePercentage)
            {
                this.LevelUps.Add(settlePercentage);
                this.IsCelebratingLevelUp = true;
            }

            public void SetTo(float percentage)
            {
                this.LastSet = percentage;
                this.IsCelebratingLevelUp = false;
            }

            public void SetLevel(int level) => this.Level = level;
        }

        private sealed class FakeFlight : IXpOrbFlight
        {
            public List<Launch> Launches { get; } = new();
            public int Emphasized { get; private set; }
            public int Cancels { get; private set; }
            public bool Accept { get; set; } = true;

            public bool TryLaunch(
                Vector3 origin,
                int orbCount,
                float scale,
                Action onFirstArrived,
                Action onOrbFinished)
            {
                this.Launches.Add(new Launch(onFirstArrived, onOrbFinished, orbCount));
                return this.Accept;
            }

            public void EmphasizeOne() => this.Emphasized++;

            public void CancelAll() => this.Cancels++;
        }

        private sealed class Launch
        {
            private readonly Action onFirstArrived;
            private readonly Action onOrbFinished;

            public Launch(Action onFirstArrived, Action onOrbFinished, int orbCount)
            {
                this.onFirstArrived = onFirstArrived;
                this.onOrbFinished = onOrbFinished;
                this.OrbCount = orbCount;
            }

            public int OrbCount { get; }

            public void Arrive()
            {
                this.onOrbFinished?.Invoke();
                this.onFirstArrived?.Invoke();
            }
        }
    }
}
