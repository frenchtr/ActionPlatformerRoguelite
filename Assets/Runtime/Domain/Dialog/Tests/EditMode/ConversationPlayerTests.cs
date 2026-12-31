using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Dialog
{
    public sealed class ConversationPlayerTests
    {
        [Test]
        public void Choice_PassesReply_ThenRunsTheInvoke_AndDoesNotFinishEarly()
        {
            var calls = 0;
            var conversation = LanternConversation(() => calls++);
            var dialog = new FakeDialog();
            var finished = 0;

            try
            {
                var player = new ConversationPlayer();
                Assert.That(player.TryStart(conversation, dialog, () => finished++), Is.True);
                Assert.That(dialog.Lines[0], Is.EqualTo("Tell me what you carry."));
                Assert.That(dialog.Options[0], Is.EqualTo(new[] { "I carry a wound." }));
                Assert.That(dialog.Replies[0], Is.EqualTo(new[] { "Then let the lantern lick it clean." }));
                Assert.That(calls, Is.EqualTo(0));
                Assert.That(finished, Is.EqualTo(0));

                dialog.Choose(0);

                Assert.That(calls, Is.EqualTo(1));
                Assert.That(finished, Is.EqualTo(1));
                Assert.That(player.IsRunning, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(conversation);
            }
        }

        [Test]
        public void SecondBeat_OpensAfterTheFirstChoice()
        {
            var conversation = ScriptableObject.CreateInstance<ConversationAsset>();
            conversation.SetCompiled(
                default,
                0,
                new[]
                {
                    ConversationNode.Beat(default, null, "First.", string.Empty, new[] { 1 }),
                    ConversationNode.Choice(default, "Go on.", "And then.", 2),
                    ConversationNode.Beat(default, null, "Second.", string.Empty, new[] { 3 }),
                    ConversationNode.Choice(default, "Done.", string.Empty, ConversationNode.None),
                });
            var dialog = new FakeDialog();
            var finished = 0;

            try
            {
                var player = new ConversationPlayer();
                Assert.That(player.TryStart(conversation, dialog, () => finished++), Is.True);
                Assert.That(dialog.Lines, Is.EqualTo(new[] { "First." }));

                dialog.Choose(0);

                Assert.That(dialog.Lines, Is.EqualTo(new[] { "First.", "Second." }));
                Assert.That(dialog.Replies[0], Is.EqualTo(new[] { "And then." }));
                Assert.That(finished, Is.EqualTo(0));

                dialog.Choose(0);

                Assert.That(finished, Is.EqualTo(1));
                Assert.That(player.IsRunning, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(conversation);
            }
        }

        [Test]
        public void InvokeLoop_StopsAtTheStepCap()
        {
            var calls = 0;
            var invoke = ConversationNode.Invoke(default, null, 0);
            invoke.Action.AddListener(() => calls++);
            var conversation = ScriptableObject.CreateInstance<ConversationAsset>();
            conversation.SetCompiled(default, 0, new[] { invoke });
            var finished = 0;
            LogAssert.Expect(LogType.Error, ConversationPlayer.StepCapMessage);

            try
            {
                var player = new ConversationPlayer();
                Assert.That(player.TryStart(conversation, new FakeDialog(), () => finished++), Is.True);
                Assert.That(calls, Is.EqualTo(ConversationPlayer.StepCap));
                Assert.That(finished, Is.EqualTo(1));
                Assert.That(player.IsRunning, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(conversation);
            }
        }

        private static ConversationAsset LanternConversation(System.Action onCall)
        {
            var invoke = ConversationNode.Invoke(default, null, ConversationNode.None);
            invoke.Action.AddListener(() => onCall());
            var asset = ScriptableObject.CreateInstance<ConversationAsset>();
            asset.SetCompiled(
                default,
                0,
                new[]
                {
                    ConversationNode.Beat(default, null, "Tell me what you carry.", string.Empty, new[] { 1 }),
                    ConversationNode.Choice(default, "I carry a wound.", "Then let the lantern lick it clean.", 2),
                    invoke,
                });
            return asset;
        }

        [Test]
        public void Statement_ShowsContinue_ThenTheNextBeat()
        {
            var conversation = ScriptableObject.CreateInstance<ConversationAsset>();
            conversation.SetCompiled(
                default,
                0,
                new[]
                {
                    ConversationNode.Beat(default, null, "The dark is hungry.", string.Empty, System.Array.Empty<int>(), 1),
                    ConversationNode.Beat(default, null, "What do you carry?", string.Empty, new[] { 2 }),
                    ConversationNode.Choice(default, "Nothing.", string.Empty, ConversationNode.None),
                });
            var dialog = new FakeDialog();
            var finished = 0;

            try
            {
                var player = new ConversationPlayer();
                Assert.That(player.TryStart(conversation, dialog, () => finished++), Is.True);
                Assert.That(dialog.Lines, Is.EqualTo(new[] { "The dark is hungry." }));
                Assert.That(dialog.Options[0], Is.EqualTo(new[] { EventDialogPresenter.ContinueLabel }));
                Assert.That(finished, Is.EqualTo(0));

                dialog.Choose(0);

                Assert.That(dialog.Lines, Is.EqualTo(new[] { "The dark is hungry.", "What do you carry?" }));
                Assert.That(dialog.Options[1], Is.EqualTo(new[] { "Nothing." }));
                Assert.That(finished, Is.EqualTo(0));

                dialog.Choose(0);

                Assert.That(finished, Is.EqualTo(1));
                Assert.That(player.IsRunning, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(conversation);
            }
        }

        [Test]
        public void Beat_ShowsTheSpeakerLineAndVerbAsSeparateParts()
        {
            var speaker = ScriptableObject.CreateInstance<Speaker>();
            speaker.name = "The Speaker";
            var conversation = ScriptableObject.CreateInstance<ConversationAsset>();
            conversation.SetCompiled(
                default,
                0,
                new[]
                {
                    ConversationNode.Beat(
                        default,
                        speaker,
                        "Then perhaps my final act won't be another death.",
                        "He hands you the sealed letter.",
                        new[] { 1 }),
                    ConversationNode.Choice(default, "Take it.", string.Empty, ConversationNode.None),
                });
            var dialog = new FakeDialog();

            try
            {
                var player = new ConversationPlayer();
                Assert.That(player.TryStart(conversation, dialog, () => { }), Is.True);
                Assert.That(dialog.Speakers, Is.EqualTo(new[] { "The Speaker" }));
                Assert.That(dialog.Lines, Is.EqualTo(new[] { "Then perhaps my final act won't be another death." }));
                Assert.That(dialog.Verbs, Is.EqualTo(new[] { "He hands you the sealed letter." }));
            }
            finally
            {
                Object.DestroyImmediate(conversation);
                Object.DestroyImmediate(speaker);
            }
        }

        [Test]
        public void End_StillFinishes()
        {
            var conversation = ScriptableObject.CreateInstance<ConversationAsset>();
            conversation.SetCompiled(
                default,
                0,
                new[]
                {
                    ConversationNode.Beat(default, null, "Done.", string.Empty, new[] { 1 }),
                    ConversationNode.Choice(default, "Leave.", string.Empty, 2),
                    ConversationNode.End(default),
                });
            var dialog = new FakeDialog();
            var finished = 0;

            try
            {
                var player = new ConversationPlayer();
                Assert.That(player.TryStart(conversation, dialog, () => finished++), Is.True);
                dialog.Choose(0);
                Assert.That(finished, Is.EqualTo(1));
                Assert.That(player.IsRunning, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(conversation);
            }
        }

        private sealed class FakeDialog : IConversationDialog
        {
            private System.Action<int> pending;

            public List<string> Lines { get; } = new List<string>();

            public List<string[]> Options { get; } = new List<string[]>();

            public List<string[]> Replies { get; } = new List<string[]>();

            public List<string> Speakers { get; } = new List<string>();

            public List<string> Verbs { get; } = new List<string>();

            public bool TryShow(
                Speaker speaker,
                string line,
                string verb,
                IReadOnlyList<string> options,
                IReadOnlyList<string> replies,
                System.Action<int> onChosen)
            {
                this.Speakers.Add(speaker != null ? speaker.DisplayName : string.Empty);
                this.Lines.Add(line);
                this.Verbs.Add(verb);
                this.Options.Add(Copy(options));
                this.Replies.Add(Copy(replies));
                this.pending = onChosen;
                return true;
            }

            public void Choose(int index)
            {
                var chosen = this.pending;
                this.pending = null;
                chosen?.Invoke(index);
            }

            private static string[] Copy(IReadOnlyList<string> values)
            {
                var copy = new string[values != null ? values.Count : 0];
                for (var i = 0; i < copy.Length; i++)
                {
                    copy[i] = values[i];
                }

                return copy;
            }
        }
    }
}
