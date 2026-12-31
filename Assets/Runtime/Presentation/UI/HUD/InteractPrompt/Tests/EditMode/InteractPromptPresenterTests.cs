using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.InteractPrompt;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.InteractPrompt
{
    public sealed class InteractPromptPresenterTests
    {
        [Test]
        public void ShowSignal_ShowsLabel_HideSignal_Hides()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new InteractPromptPresenter(view, bus);
            presenter.Initialize();

            var source = new object();
            bus.Publish(new InteractPromptSignal
            {
                Source = source,
                Visible = true,
                Label = "[E] Shop",
            });

            Assert.That(view.LastLabel, Is.EqualTo("[E] Shop"));
            Assert.That(view.IsVisible, Is.True);

            bus.Publish(new InteractPromptSignal
            {
                Source = source,
                Visible = false,
            });

            Assert.That(view.IsVisible, Is.False);
            presenter.Dispose();
        }

        [Test]
        public void InputLock_HidesPromptWhileLocked_RestoresAfterUnlock()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            try
            {
                var presenter = new InteractPromptPresenter(view, bus, gate);
                presenter.Initialize();

                var source = new object();
                bus.Publish(new InteractPromptSignal
                {
                    Source = source,
                    Visible = true,
                    Label = "[E] Shop",
                });
                Assert.That(view.IsVisible, Is.True);

                gate.PushLock("ui");
                Assert.That(view.IsVisible, Is.False);

                gate.PopLock("ui");
                for (var i = 0; i < GameplayInputGate.DefaultUiReleaseHoldFrames; i++)
                {
                    gate.Tick();
                }

                Assert.That(view.IsVisible, Is.True);
                Assert.That(view.LastLabel, Is.EqualTo("[E] Shop"));

                presenter.Dispose();
            }
            finally
            {
                Object.DestroyImmediate(gate);
            }
        }

        private sealed class FakeView : IInteractPromptView
        {
            public bool IsVisible { get; private set; }

            public string LastLabel { get; private set; } = string.Empty;

            public void Show(string label)
            {
                this.LastLabel = label ?? string.Empty;
                this.IsVisible = true;
            }

            public void Hide()
            {
                this.IsVisible = false;
            }
        }
    }
}
