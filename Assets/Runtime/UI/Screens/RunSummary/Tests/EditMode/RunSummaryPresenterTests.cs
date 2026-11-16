using System;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.RunSummary
{
    public class RunSummaryPresenterTests
    {
        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
        }

        [Test]
        public void RunEnded_RequestsShowWithSummary()
        {
            var bus = new SignalBus();
            var view = new FakeView();
            RunSummaryData? shown = null;
            var returnClicked = false;

            using var presenter = new RunSummaryPresenter(
                view,
                bus,
                onShowRequested: data => shown = data,
                onReturnToHub: () => returnClicked = true);
            presenter.Initialize();

            var summary = new RunSummaryData
            {
                Outcome = RunOutcome.Death,
                DurationSeconds = 12f,
                Level = 2,
                Kills = 4,
                Build = Array.Empty<RunChoiceSummary>(),
                CurrencyEarned = 5,
            };

            bus.Publish(new RunEndedSignal { Outcome = RunOutcome.Death, Summary = summary });

            Assert.That(shown.HasValue, Is.True);
            Assert.That(shown.Value.Kills, Is.EqualTo(4));
            Assert.That(returnClicked, Is.False);
        }

        [Test]
        public void ReturnToHub_ResetsTimeScale_AndInvokesCallback()
        {
            var bus = new SignalBus();
            var view = new FakeView();
            var returned = false;
            Time.timeScale = 0f;

            using var presenter = new RunSummaryPresenter(
                view,
                bus,
                onShowRequested: _ => { },
                onReturnToHub: () => returned = true);
            presenter.Initialize();

            view.ClickReturn();

            Assert.That(returned, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        private sealed class FakeView : IRunSummaryView
        {
            public event Action ReturnToHubClicked;

            public void Show(RunSummaryData summary)
            {
            }

            public void Hide()
            {
            }

            public void ClickReturn()
            {
                this.ReturnToHubClicked?.Invoke();
            }
        }
    }
}
