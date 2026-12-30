using System;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.RunSummary
{
    public sealed class RunSummaryPresenter : IDisposable
    {
        private readonly IRunSummaryView view;
        private readonly ISignalBus signalBus;
        private readonly Action<RunSummaryData> onShowRequested;
        private readonly Action onReturnToHub;
        private RunSummaryData? pendingDeath;
        private bool defeatFinishedEarly;

        public RunSummaryPresenter(
            IRunSummaryView view,
            ISignalBus signalBus,
            Action<RunSummaryData> onShowRequested,
            Action onReturnToHub)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
            this.signalBus = signalBus ?? throw new ArgumentNullException(nameof(signalBus));
            this.onShowRequested = onShowRequested;
            this.onReturnToHub = onReturnToHub;
        }

        public void Initialize()
        {
            this.view.Hide();
            this.view.CloseClicked += this.OnReturnToHubClicked;
            this.signalBus.Subscribe<RunEndedSignal>(this.OnRunEnded);
            this.signalBus.Subscribe<PlayerDefeatCompletedSignal>(this.OnDefeatCompleted);
        }

        public void Dispose()
        {
            this.view.CloseClicked -= this.OnReturnToHubClicked;
            this.signalBus.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
            this.signalBus.Unsubscribe<PlayerDefeatCompletedSignal>(this.OnDefeatCompleted);
        }

        public void Present(RunSummaryData summary, bool offerEndlessContinue = false)
        {
            var presentation = Map(summary);
            this.view.Show(new RunSummaryPresentation
            {
                Title = presentation.Title,
                DetailsText = presentation.DetailsText,
                Build = presentation.Build,
                OfferEndlessContinue = offerEndlessContinue,
            });
        }

        public static RunSummaryPresentation Map(RunSummaryData summary)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"Time: {FormatDuration(summary.DurationSeconds)}");
            builder.AppendLine($"Level: {summary.Level}");
            builder.AppendLine($"Kills: {summary.Kills}");
            builder.AppendLine($"Currency: +{summary.CurrencyEarned}");

            return new RunSummaryPresentation
            {
                Title = summary.Outcome == RunOutcome.Victory ? "Victory" : "Defeat",
                DetailsText = builder.ToString().TrimEnd(),
                Build = summary.Build ?? Array.Empty<RunChoiceSummary>(),
            };
        }

        public static string FormatDuration(float seconds)
        {
            var total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            var minutes = total / 60;
            var secs = total % 60;
            return $"{minutes:00}:{secs:00}";
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            if (signal.Outcome != RunOutcome.Death)
            {
                this.pendingDeath = null;
                this.defeatFinishedEarly = false;
                this.onShowRequested?.Invoke(signal.Summary);
                return;
            }

            // The shot can finish in the same death dispatch when no playable is assigned.
            // Remembering that completion keeps the summary from sticking, and does not show
            // anything until a death summary exists.
            if (this.defeatFinishedEarly)
            {
                this.defeatFinishedEarly = false;
                this.onShowRequested?.Invoke(signal.Summary);
                return;
            }

            this.pendingDeath = signal.Summary;
        }

        private void OnDefeatCompleted(PlayerDefeatCompletedSignal _)
        {
            if (!this.pendingDeath.HasValue)
            {
                this.defeatFinishedEarly = true;
                return;
            }

            var summary = this.pendingDeath.Value;
            this.pendingDeath = null;
            this.onShowRequested?.Invoke(summary);
        }

        private void OnReturnToHubClicked()
        {
            // Pause restore is owned by UIController via PausesGameplay.
            this.onReturnToHub?.Invoke();
        }
    }
}
