using System;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.GameOver;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.GameOver
{
    public class GameOverPresenterTests
    {
        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [Test]
        public void PlayerKilled_ShowsViewAndPausesTime()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth();
            var view = new FakeGameOverView();
            using var presenter = new GameOverPresenter(view, bus, player);
            presenter.Initialize();

            bus.Publish(new KilledSignal { Target = player });

            Assert.That(view.IsVisible, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(0f));
        }

        [Test]
        public void OtherEntityKilled_DoesNotShowView()
        {
            var bus = new SignalBus();
            var player = new FakeHasHealth();
            var other = new FakeHasHealth();
            var view = new FakeGameOverView();
            using var presenter = new GameOverPresenter(view, bus, player);
            presenter.Initialize();

            bus.Publish(new KilledSignal { Target = other });

            Assert.That(view.IsVisible, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        private sealed class FakeHasHealth : IHasHealth
        {
            public IHealth Health => null;
        }

        private sealed class FakeGameOverView : IGameOverView
        {
            public event Action RestartClicked;

            public bool IsVisible { get; private set; }

            public void Show()
            {
                this.IsVisible = true;
            }

            public void Hide()
            {
                this.IsVisible = false;
            }
        }
    }
}
