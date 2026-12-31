using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RoomClearedBanner;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Encounters.RoomClearedBanner
{
    public sealed class RoomClearedBannerPresenterTests
    {
        [Test]
        public void RoomCleared_PlaysBanner()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RoomClearedBannerPresenter(view, bus);
            presenter.Initialize();

            bus.Publish(new RoomClearedSignal { RoomId = "Horde_01" });

            Assert.That(view.PlayCalls, Is.EqualTo(1));
            presenter.Dispose();
        }

        [Test]
        public void RoomCleared_WhenSuppressGoldReward_DoesNotPlay()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RoomClearedBannerPresenter(view, bus);
            presenter.Initialize();

            bus.Publish(new RoomClearedSignal
            {
                RoomId = "ShopStub",
                SuppressGoldReward = true,
            });

            Assert.That(view.PlayCalls, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void RoomCleared_WhenClearFanfareSuppressed_DoesNotPlay()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RoomClearedBannerPresenter(view, bus);
            presenter.Initialize();

            bus.Publish(new RoomClearedSignal
            {
                RoomId = "Boss",
                SuppressClearFanfare = true,
            });

            Assert.That(view.PlayCalls, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void RoomCleared_WhilePlaying_IgnoresRetrigger()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RoomClearedBannerPresenter(view, bus);
            presenter.Initialize();
            view.IsPlaying = true;

            bus.Publish(new RoomClearedSignal { RoomId = "Horde_01" });

            Assert.That(view.PlayCalls, Is.EqualTo(0));
            presenter.Dispose();
        }

        [Test]
        public void Dispose_UnsubscribesFromSignals()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RoomClearedBannerPresenter(view, bus);
            presenter.Initialize();
            presenter.Dispose();

            bus.Publish(new RoomClearedSignal { RoomId = "Horde_01" });

            Assert.That(view.PlayCalls, Is.EqualTo(0));
        }

        private sealed class FakeView : IRoomClearedBannerView
        {
            public bool IsPlaying { get; set; }

            public int PlayCalls { get; private set; }

            public int ResetCalls { get; private set; }

            public void Play()
            {
                this.PlayCalls++;
                this.IsPlaying = true;
            }

            public void Reset()
            {
                this.ResetCalls++;
                this.IsPlaying = false;
            }
        }
    }
}
