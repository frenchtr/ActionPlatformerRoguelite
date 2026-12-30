using System;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.RunSummary;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.RunSummary
{
    public class RunSummaryPresenterTests
    {
        [Test]
        public void DeathRunEnded_ShowsSummaryAfterDefeatSequence()
        {
            var bus = new SignalBus();
            var view = new FakeView();
            RunSummaryData? shown = null;

            using var presenter = new RunSummaryPresenter(
                view,
                bus,
                onShowRequested: data => shown = data,
                onReturnToHub: () => { });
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
            Assert.That(shown.HasValue, Is.False);

            bus.Publish(new PlayerDefeatCompletedSignal());

            Assert.That(shown.HasValue, Is.True);
            Assert.That(shown.Value.Kills, Is.EqualTo(4));
            Assert.That(shown.Value.Outcome, Is.EqualTo(RunOutcome.Death));
        }

        [Test]
        public void VictoryRunEnded_ShowsSummaryImmediately()
        {
            var bus = new SignalBus();
            var view = new FakeView();
            RunSummaryData? shown = null;

            using var presenter = new RunSummaryPresenter(
                view,
                bus,
                onShowRequested: data => shown = data,
                onReturnToHub: () => { });
            presenter.Initialize();

            bus.Publish(new RunEndedSignal
            {
                Outcome = RunOutcome.Victory,
                Summary = new RunSummaryData
                {
                    Outcome = RunOutcome.Victory,
                    Kills = 3,
                    Build = Array.Empty<RunChoiceSummary>(),
                },
            });

            Assert.That(shown.HasValue, Is.True);
            Assert.That(shown.Value.Outcome, Is.EqualTo(RunOutcome.Victory));
        }

        [Test]
        public void DefeatCompleted_WithoutPendingDeath_DoesNotShow()
        {
            var bus = new SignalBus();
            var view = new FakeView();
            var shown = 0;

            using var presenter = new RunSummaryPresenter(
                view,
                bus,
                onShowRequested: _ => shown++,
                onReturnToHub: () => { });
            presenter.Initialize();

            bus.Publish(new PlayerDefeatCompletedSignal());

            Assert.That(shown, Is.EqualTo(0));
        }

        [Test]
        public void DefeatCompleted_BeforeDeathSummary_StillShowsThatDeath()
        {
            var bus = new SignalBus();
            var view = new FakeView();
            RunSummaryData? shown = null;

            using var presenter = new RunSummaryPresenter(
                view,
                bus,
                onShowRequested: data => shown = data,
                onReturnToHub: () => { });
            presenter.Initialize();

            bus.Publish(new PlayerDefeatCompletedSignal());
            Assert.That(shown.HasValue, Is.False);

            bus.Publish(new RunEndedSignal
            {
                Outcome = RunOutcome.Death,
                Summary = new RunSummaryData
                {
                    Outcome = RunOutcome.Death,
                    Kills = 8,
                    Build = Array.Empty<RunChoiceSummary>(),
                },
            });

            Assert.That(shown.HasValue, Is.True);
            Assert.That(shown.Value.Kills, Is.EqualTo(8));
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
            Assert.That(view.LastPresentation.OfferEndlessContinue, Is.False);

            presenter.Present(summary, offerEndlessContinue: true);

            Assert.That(view.LastPresentation.OfferEndlessContinue, Is.True);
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
            public event Action CloseClicked;

            public event Action ContinueEndlessClicked;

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
                this.CloseClicked?.Invoke();
            }

            public void ClickContinue()
            {
                this.ContinueEndlessClicked?.Invoke();
            }
        }
    }
}
