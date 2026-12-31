using System;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.BossVictoryBanner;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Encounters.BossVictoryBanner
{
    public sealed class BossVictoryBannerPresenterTests
    {
        [Test]
        public void Request_PlaysOnce_AndFinishPublishes()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var finished = 0;
            bus.Subscribe<BossVictoryFanfareFinishedSignal>(_ => finished++);
            var presenter = new BossVictoryBannerPresenter(view, bus);
            presenter.Initialize();

            var request = new BossVictoryFanfareRequest();
            bus.Publish(new BossVictoryFanfareRequestedSignal { Request = request });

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
            var presenter = new BossVictoryBannerPresenter(view, bus);
            presenter.Initialize();

            bus.Publish(new BossVictoryFanfareRequestedSignal { Request = new BossVictoryFanfareRequest() });
            var second = new BossVictoryFanfareRequest();
            bus.Publish(new BossVictoryFanfareRequestedSignal { Request = second });

            Assert.That(view.PlayCalls, Is.EqualTo(1));
            Assert.That(second.Accepted, Is.True);
            presenter.Dispose();
        }

        [Test]
        public void Dispose_UnsubscribesFromSignals()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new BossVictoryBannerPresenter(view, bus);
            presenter.Initialize();
            presenter.Dispose();

            var request = new BossVictoryFanfareRequest();
            bus.Publish(new BossVictoryFanfareRequestedSignal { Request = request });

            Assert.That(view.PlayCalls, Is.EqualTo(0));
            Assert.That(request.Accepted, Is.False);
        }

        private sealed class FakeView : IBossVictoryBannerView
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
