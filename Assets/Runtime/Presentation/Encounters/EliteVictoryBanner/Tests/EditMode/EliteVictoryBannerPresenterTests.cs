using System;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.EliteVictoryBanner;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Encounters.EliteVictoryBanner
{
    public sealed class EliteVictoryBannerPresenterTests
    {
        [Test]
        public void Request_PlaysOnce_AndFinishPublishes()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var finished = 0;
            bus.Subscribe<EliteVictoryFanfareFinishedSignal>(_ => finished++);
            var presenter = new EliteVictoryBannerPresenter(view, bus);
            presenter.Initialize();

            var request = new EliteVictoryFanfareRequest();
            bus.Publish(new EliteVictoryFanfareRequestedSignal { Request = request });

            Assert.That(request.Accepted, Is.True);
            Assert.That(view.PlayCalls, Is.EqualTo(1));
            Assert.That(finished, Is.EqualTo(0));

            view.Complete();

            Assert.That(finished, Is.EqualTo(1));
            presenter.Dispose();
        }

        [Test]
        public void Request_WhilePlaying_IgnoresRetrigger()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new EliteVictoryBannerPresenter(view, bus);
            presenter.Initialize();

            bus.Publish(new EliteVictoryFanfareRequestedSignal { Request = new EliteVictoryFanfareRequest() });
            var second = new EliteVictoryFanfareRequest();
            bus.Publish(new EliteVictoryFanfareRequestedSignal { Request = second });

            Assert.That(view.PlayCalls, Is.EqualTo(1));
            Assert.That(second.Accepted, Is.True);
            presenter.Dispose();
        }

        [Test]
        public void Dispose_UnsubscribesFromSignals()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new EliteVictoryBannerPresenter(view, bus);
            presenter.Initialize();
            presenter.Dispose();

            var request = new EliteVictoryFanfareRequest();
            bus.Publish(new EliteVictoryFanfareRequestedSignal { Request = request });

            Assert.That(view.PlayCalls, Is.EqualTo(0));
            Assert.That(request.Accepted, Is.False);
        }

        private sealed class FakeView : IEliteVictoryBannerView
        {
            private Action onFinished;

            public bool IsPlaying { get; private set; }

            public int PlayCalls { get; private set; }

            public void Play(Action onFinished)
            {
                this.PlayCalls++;
                this.IsPlaying = true;
                this.onFinished = onFinished;
            }

            public void Complete()
            {
                var finished = this.onFinished;
                this.onFinished = null;
                this.IsPlaying = false;
                finished?.Invoke();
            }

            public void Reset()
            {
                this.IsPlaying = false;
                this.onFinished = null;
            }
        }
    }
}
