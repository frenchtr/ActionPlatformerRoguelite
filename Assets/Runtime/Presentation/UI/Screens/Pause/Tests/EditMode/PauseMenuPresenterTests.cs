using System;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.Pause;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.Pause
{
    public class PauseMenuPresenterTests
    {
        [Test]
        public void Present_ShowsReturnHomeOnlyWhenTheRunIsActive()
        {
            var view = new FakeView();
            using var presenter = new PauseMenuPresenter(view, () => { }, () => { });
            presenter.Initialize();

            presenter.Present(showReturnHome: true);
            Assert.That(view.LastShowReturnHome, Is.True);

            presenter.Present(showReturnHome: false);
            Assert.That(view.LastShowReturnHome, Is.False);
        }

        [Test]
        public void Resume_InvokesCallback()
        {
            var view = new FakeView();
            var resumed = false;
            using var presenter = new PauseMenuPresenter(view, () => resumed = true, () => { });
            presenter.Initialize();

            view.ClickResume();

            Assert.That(resumed, Is.True);
        }

        [Test]
        public void ReturnHome_InvokesCallback()
        {
            var view = new FakeView();
            var returned = false;
            using var presenter = new PauseMenuPresenter(view, () => { }, () => returned = true);
            presenter.Initialize();

            view.ClickReturnHome();

            Assert.That(returned, Is.True);
        }

        [Test]
        public void Settings_InvokesCallback()
        {
            var view = new FakeView();
            var opened = false;
            using var presenter = new PauseMenuPresenter(view, () => { }, () => { }, () => opened = true);
            presenter.Initialize();

            view.ClickSettings();

            Assert.That(opened, Is.True);
        }

        private sealed class FakeView : IPauseMenuView
        {
            public bool? LastShowReturnHome { get; private set; }

            public int HideCalls { get; private set; }

            public event Action ResumeClicked;

            public event Action SettingsClicked;

            public event Action ReturnHomeClicked;

            public void Show(bool showReturnHome)
            {
                this.LastShowReturnHome = showReturnHome;
            }

            public void Hide()
            {
                this.HideCalls++;
            }

            public void SetInteractable(bool interactable)
            {
            }

            public void ClickResume()
            {
                this.ResumeClicked?.Invoke();
            }

            public void ClickSettings()
            {
                this.SettingsClicked?.Invoke();
            }

            public void ClickReturnHome()
            {
                this.ReturnHomeClicked?.Invoke();
            }
        }
    }
}
