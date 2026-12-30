using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.SealedGateHint;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.SealedGateHint;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.SealedGateHint
{
    public sealed class SealedGateHintPresenterTests
    {
        [Test]
        public void ShowSignal_Shows_HideFromSameSource_Hides()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new SealedGateHintPresenter(view, bus);
            presenter.Initialize();

            var source = new object();
            bus.Publish(new SealedGateHintSignal
            {
                Source = source,
                Visible = true,
            });

            Assert.That(view.ShowCount, Is.EqualTo(1));
            Assert.That(view.IsVisible, Is.True);

            bus.Publish(new SealedGateHintSignal
            {
                Source = source,
                Visible = false,
            });

            Assert.That(view.IsVisible, Is.False);
            presenter.Dispose();
        }

        [Test]
        public void HideFromAnotherSource_LeavesTheHintUp()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new SealedGateHintPresenter(view, bus);
            presenter.Initialize();

            var source = new object();
            bus.Publish(new SealedGateHintSignal
            {
                Source = source,
                Visible = true,
            });

            bus.Publish(new SealedGateHintSignal
            {
                Source = new object(),
                Visible = false,
            });

            Assert.That(view.IsVisible, Is.True);
            presenter.Dispose();
            Assert.That(view.IsVisible, Is.False);
        }

        [Test]
        public void InputLock_HidesHintWhileLocked_RestoresAfterUnlock()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            try
            {
                var presenter = new SealedGateHintPresenter(view, bus, gate);
                presenter.Initialize();

                bus.Publish(new SealedGateHintSignal
                {
                    Source = new object(),
                    Visible = true,
                });
                Assert.That(view.IsVisible, Is.True);

                gate.PushLock("sealed-gate-test");
                Assert.That(view.IsVisible, Is.False);

                gate.PopLock("sealed-gate-test");
                Assert.That(view.IsVisible, Is.True);

                presenter.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }

        private sealed class FakeView : ISealedGateHintView
        {
            public bool IsVisible { get; private set; }

            public int ShowCount { get; private set; }

            public void Show()
            {
                this.IsVisible = true;
                this.ShowCount++;
            }

            public void Hide()
            {
                this.IsVisible = false;
            }
        }
    }
}
