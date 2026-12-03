using System;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.RunSummary
{
    public class RunSummaryPresenterTests
    {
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
        public void ReturnToHub_InvokesCallback()
        {
            var bus = new SignalBus();
            var view = new FakeView();
            var returned = false;

            using var presenter = new RunSummaryPresenter(
                view,
                bus,
                onShowRequested: _ => { },
                onReturnToHub: () => returned = true);
            presenter.Initialize();

            view.ClickReturn();

            Assert.That(returned, Is.True);
        }

        [Test]
        public void Present_MapsDomainSummaryToPresentation()
        {
            var bus = new SignalBus();
            var view = new FakeView();

            using var presenter = new RunSummaryPresenter(
                view,
                bus,
                onShowRequested: _ => { },
                onReturnToHub: () => { });
            presenter.Initialize();

            var summary = new RunSummaryData
            {
                Outcome = RunOutcome.Victory,
                DurationSeconds = 125f,
                Level = 3,
                Kills = 10,
                Build = Array.Empty<RunChoiceSummary>(),
                CurrencyEarned = 7,
            };

            presenter.Present(summary);

            Assert.That(view.LastPresentation.Title, Is.EqualTo("Victory"));
            Assert.That(view.LastPresentation.DetailsText, Does.Contain("Time: 02:05"));
            Assert.That(view.LastPresentation.DetailsText, Does.Contain("Level: 3"));
            Assert.That(view.LastPresentation.DetailsText, Does.Contain("Kills: 10"));
            Assert.That(view.LastPresentation.DetailsText, Does.Contain("Currency: +7"));
        }

        [Test]
        public void Map_DefeatTitle_AndFormatsDuration()
        {
            var presentation = RunSummaryPresenter.Map(new RunSummaryData
            {
                Outcome = RunOutcome.Death,
                DurationSeconds = 9.9f,
                Level = 1,
                Kills = 0,
                Build = Array.Empty<RunChoiceSummary>(),
                CurrencyEarned = 0,
            });

            Assert.That(presentation.Title, Is.EqualTo("Defeat"));
            Assert.That(RunSummaryPresenter.FormatDuration(9.9f), Is.EqualTo("00:09"));
            Assert.That(presentation.DetailsText, Does.Contain("Time: 00:09"));
        }

        private sealed class FakeView : IRunSummaryView
        {
            public event Action ReturnToHubClicked;

            public RunSummaryPresentation LastPresentation { get; private set; }

            public void Show(RunSummaryPresentation presentation)
            {
                this.LastPresentation = presentation;
            }

            public void Hide()
            {
            }

            public void SetReturnInteractable(bool interactable)
            {
            }

            public void ClickReturn()
            {
                this.ReturnToHubClicked?.Invoke();
            }
        }
    }
}
