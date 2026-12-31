using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.Screens.EventDialog
{
    public sealed class EventDialogPresenterTests
    {
        private const string Line =
            "Careful, traveler. The dark here is hungry, and I have only the one light left to burn. Tell me what you carry, and I'll trade you something for it.";

        [Test]
        public void Open_ShowsLineAndThreeOptions_ChoiceReportsIndex()
        {
            var view = new FakeView();
            int? chosen = null;
            var presenter = new EventDialogPresenter(view, index => chosen = index);
            presenter.Initialize();
            presenter.Open(new EventDialogContent(
                Line,
                "I carry a grudge.",
                "I carry a wound.",
                "I carry nothing at all."));

            Assert.That(presenter.IsOpen, Is.True);
            Assert.That(view.IsVisible, Is.True);
            Assert.That(view.LastSpeaker, Is.Empty);
            Assert.That(view.LastRole, Is.Empty);
            Assert.That(view.LastLine, Is.EqualTo(Line));
            Assert.That(view.LastVerb, Is.Empty);
            Assert.That(view.LastOptions, Is.Not.Null);
            Assert.That(view.LastOptions.Count, Is.EqualTo(3));
            Assert.That(view.LastOptions[0], Is.EqualTo("I carry a grudge."));
            Assert.That(view.LastOptions[1], Is.EqualTo("I carry a wound."));
            Assert.That(view.LastOptions[2], Is.EqualTo("I carry nothing at all."));

            view.Raise(1);

            Assert.That(chosen, Is.EqualTo(1));
            Assert.That(presenter.IsOpen, Is.False);
            Assert.That(view.IsVisible, Is.False);
            Assert.That(presenter.TryChoose(1), Is.False);
            Assert.That(chosen, Is.EqualTo(1));
            presenter.Dispose();
        }

        [Test]
        public void Open_WithReplies_ShowsTheReplyBeforeReportingTheChoice()
        {
            var view = new FakeView();
            int? chosen = null;
            var presenter = new EventDialogPresenter(view, index => chosen = index);
            presenter.Initialize();
            presenter.Open(
                new EventDialogContent(Line, "I carry a grudge.", "I carry a wound.", "I carry nothing at all."),
                new[]
                {
                    "A sharp thing to carry. Let it sharpen what you swing.",
                    "Then let the lantern lick it clean.",
                    "Ah. Then you have room for something borrowed. Do not ask who it belongs to.",
                });

            view.Raise(2);

            Assert.That(chosen.HasValue, Is.False);
            Assert.That(presenter.IsOpen, Is.True);
            Assert.That(view.IsVisible, Is.True);
            Assert.That(
                presenter.Line,
                Is.EqualTo("Ah. Then you have room for something borrowed. Do not ask who it belongs to."));
            Assert.That(presenter.Options.Count, Is.EqualTo(1));
            Assert.That(presenter.Options[0], Is.EqualTo(EventDialogPresenter.ContinueLabel));
            Assert.That(presenter.TryChoose(1), Is.False);
            Assert.That(chosen.HasValue, Is.False);

            Assert.That(presenter.TryChoose(0), Is.True);
            Assert.That(chosen, Is.EqualTo(2));
            Assert.That(presenter.IsOpen, Is.False);
            Assert.That(view.IsVisible, Is.False);
            presenter.Dispose();
        }

        [Test]
        public void Open_WithTwoOptions_ReportsTheChosenIndex()
        {
            var view = new FakeView();
            int? chosen = null;
            var presenter = new EventDialogPresenter(view, index => chosen = index);
            presenter.Initialize();
            presenter.Open(new EventDialogContent(Line, new[] { "Stay.", "Go." }));

            Assert.That(view.LastOptions.Count, Is.EqualTo(2));
            view.Raise(1);
            Assert.That(chosen, Is.EqualTo(1));
            presenter.Dispose();
        }

        [Test]
        public void Open_TradeStaysUpUntilTheReply()
        {
            var view = new FakeView();
            var presenter = new EventDialogPresenter(view, _ => { });
            presenter.Initialize();
            var sacrifice = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            var replacement = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0.5f));
            var trade = new EventDialogTrade(sacrifice, "Ember", replacement, "Frost", EventDialogTrade.DefaultPrompt);
            presenter.Open(
                new EventDialogContent("Give me Ember.", new[] { "Accept", "Leave" }, trade: trade),
                new[] { "Done.", "Then keep it." });

            Assert.That(view.LastTrade.IsShown, Is.True);
            Assert.That(view.LastTrade.SacrificeName, Is.EqualTo("Ember"));
            Assert.That(view.LastTrade.ReplacementName, Is.EqualTo("Frost"));
            Assert.That(view.LastTrade.Prompt, Is.EqualTo("Trade"));

            view.Raise(0);

            Assert.That(view.LastTrade.IsShown, Is.False);
            Assert.That(view.LastLine, Is.EqualTo("Done."));
            presenter.Dispose();
            UnityEngine.Object.DestroyImmediate(sacrifice);
            UnityEngine.Object.DestroyImmediate(replacement);
        }

        [Test]
        public void Open_ShowsSpeakerLineAndVerbApart_ReplyClearsTheVerb()
        {
            var view = new FakeView();
            int? chosen = null;
            var presenter = new EventDialogPresenter(view, index => chosen = index);
            presenter.Initialize();
            presenter.Open(
                new EventDialogContent(
                    "Then perhaps my final act won't be another death.",
                    new[] { "Take it." },
                    "The Speaker",
                    "A role",
                    "He hands you the sealed letter."),
                new[] { "Keep it close." });

            Assert.That(view.LastSpeaker, Is.EqualTo("The Speaker"));
            Assert.That(view.LastRole, Is.EqualTo("A role"));
            Assert.That(view.LastLine, Is.EqualTo("Then perhaps my final act won't be another death."));
            Assert.That(view.LastVerb, Is.EqualTo("He hands you the sealed letter."));
            Assert.That(presenter.Speaker, Is.EqualTo("The Speaker"));
            Assert.That(presenter.Verb, Is.EqualTo("He hands you the sealed letter."));

            view.Raise(0);

            Assert.That(chosen.HasValue, Is.False);
            Assert.That(view.LastSpeaker, Is.EqualTo("The Speaker"));
            Assert.That(view.LastRole, Is.EqualTo("A role"));
            Assert.That(view.LastLine, Is.EqualTo("Keep it close."));
            Assert.That(view.LastVerb, Is.Empty);
            Assert.That(presenter.Verb, Is.Empty);
            presenter.Dispose();
        }

        [Test]
        public void Content_AcceptsAVerbWithoutALine()
        {
            Assert.That(
                new EventDialogContent(string.Empty, new[] { "Continue" }, verb: "He hands you the sealed letter.").IsComplete,
                Is.True);
            Assert.That(
                new EventDialogContent(" ", new[] { "Continue" }, verb: " ").IsComplete,
                Is.False);
        }

        [Test]
        public void Content_AcceptsOneToThreeOptions()
        {
            Assert.That(new EventDialogContent(Line, new[] { "Stay." }).IsComplete, Is.True);
            Assert.That(new EventDialogContent(Line, new[] { "Stay.", "Go." }).IsComplete, Is.True);
            Assert.That(new EventDialogContent(" ", new[] { "Stay." }).IsComplete, Is.False);
            Assert.That(new EventDialogContent(Line, new[] { "Stay.", " " }).IsComplete, Is.False);
            Assert.That(new EventDialogContent(Line, System.Array.Empty<string>()).IsComplete, Is.False);
            Assert.That(
                new EventDialogContent(Line, new[] { "A", "B", "C", "D" }).IsComplete,
                Is.False);
        }

        private sealed class FakeView : IEventDialogView
        {
            public event System.Action<int> OptionChosen;

            public bool IsVisible { get; private set; }

            public string LastSpeaker { get; private set; }

            public string LastRole { get; private set; }

            public string LastLine { get; private set; }

            public string LastVerb { get; private set; }

            public IReadOnlyList<string> LastOptions { get; private set; }

            public EventDialogTrade LastTrade { get; private set; }

            public void Show(
                string speaker,
                string role,
                string line,
                string verb,
                IReadOnlyList<string> options,
                EventDialogTrade trade = default)
            {
                this.LastSpeaker = speaker;
                this.LastRole = role;
                this.LastLine = line;
                this.LastVerb = verb;
                this.LastOptions = options;
                this.LastTrade = trade;
                this.IsVisible = true;
            }

            public void Hide()
            {
                this.IsVisible = false;
            }

            public void Raise(int index)
            {
                this.OptionChosen?.Invoke(index);
            }
        }
    }
}
