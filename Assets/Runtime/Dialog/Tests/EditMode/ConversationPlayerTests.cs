using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Dialog;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Dialog
{
    public sealed class ConversationPlayerTests
    {
        [Test]
        public void Choice_PassesReply_ThenGrantsKind_AndDoesNotClearTheRoom()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var offering = CreateStub("Mending", OfferingKind.Sustain);
            var pool = CreatePool(offering);
            var conversation = LanternConversation(OfferingKind.Sustain, null);
            var dialog = new FakeDialog();
            var finished = 0;
            var clears = 0;
            OfferingTakenSignal? taken = null;
            ISignalBus listener = bus;
            listener.Subscribe<RoomClearedSignal>(_ => clears++);
            listener.Subscribe<OfferingTakenSignal>(signal => taken = signal);

            try
            {
                var player = new ConversationPlayer();
                Assert.That(
                    player.TryStart(conversation, pool, null, bus, dialog, () => finished++),
                    Is.True);
                Assert.That(dialog.Lines[0], Is.EqualTo("Tell me what you carry."));
                Assert.That(dialog.Options[0], Is.EqualTo(new[] { "I carry a wound." }));
                Assert.That(dialog.Replies[0], Is.EqualTo(new[] { "Then let the lantern lick it clean." }));
                Assert.That(offering.ApplyCount, Is.EqualTo(0));
                Assert.That(finished, Is.EqualTo(0));

                dialog.Choose(0);

                Assert.That(offering.ApplyCount, Is.EqualTo(1));
                Assert.That(taken.HasValue, Is.True);
                Assert.That(taken.Value.DisplayName, Is.EqualTo("Mending"));
                Assert.That(taken.Value.Source, Is.EqualTo(RunChoiceSource.Offering));
                Assert.That(finished, Is.EqualTo(1));
                Assert.That(clears, Is.EqualTo(0));
                Assert.That(player.IsRunning, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(conversation);
                DestroyPool(pool, offering);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void SpecificOffering_SkipsThePool()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var pooled = CreateStub("Pooled", OfferingKind.Sustain);
            var specific = CreateStub("Promised", OfferingKind.Sustain);
            var pool = CreatePool(pooled);
            var conversation = LanternConversation(OfferingKind.WeaponUpgrade, specific);
            var dialog = new FakeDialog();
            var finished = 0;

            try
            {
                var player = new ConversationPlayer();
                Assert.That(player.TryStart(conversation, pool, null, bus, dialog, () => finished++), Is.True);
                dialog.Choose(0);

                Assert.That(specific.ApplyCount, Is.EqualTo(1));
                Assert.That(pooled.ApplyCount, Is.EqualTo(0));
                Assert.That(finished, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(conversation);
                DestroyPool(pool, pooled);
                Object.DestroyImmediate(specific);
                Object.DestroyImmediate(bus);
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
                    ConversationNode.Beat(default, "Keeper", "First.", new[] { 1 }),
                    ConversationNode.Choice(default, "Go on.", "And then.", 2),
                    ConversationNode.Beat(default, "Keeper", "Second.", new[] { 3 }),
                    ConversationNode.Choice(default, "Done.", string.Empty, 4),
                    ConversationNode.End(default),
                });
            var dialog = new FakeDialog();
            var finished = 0;

            try
            {
                var player = new ConversationPlayer();
                Assert.That(player.TryStart(conversation, null, null, null, dialog, () => finished++), Is.True);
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
        public void EffectLoop_StopsAtTheStepCap()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var offering = CreateStub("Loop", OfferingKind.Sustain);
            var conversation = ScriptableObject.CreateInstance<ConversationAsset>();
            conversation.SetCompiled(
                default,
                0,
                new[] { ConversationNode.Effect(default, OfferingKind.Sustain, offering, 0) });
            var finished = 0;
            LogAssert.Expect(LogType.Error, ConversationPlayer.StepCapMessage);

            try
            {
                var player = new ConversationPlayer();
                Assert.That(
                    player.TryStart(conversation, null, null, bus, new FakeDialog(), () => finished++),
                    Is.True);
                Assert.That(offering.ApplyCount, Is.EqualTo(ConversationPlayer.StepCap));
                Assert.That(finished, Is.EqualTo(1));
                Assert.That(player.IsRunning, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(conversation);
                Object.DestroyImmediate(offering);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void MissingPoolDraw_StillFinishes()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            var conversation = LanternConversation(OfferingKind.Relic, null);
            var dialog = new FakeDialog();
            var finished = 0;
            LogAssert.Expect(LogType.Warning, "[Conversation] No Relic offering could be drawn.");

            try
            {
                var player = new ConversationPlayer();
                Assert.That(player.TryStart(conversation, pool, null, bus, dialog, () => finished++), Is.True);
                dialog.Choose(0);
                Assert.That(finished, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(conversation);
                Object.DestroyImmediate(pool);
                Object.DestroyImmediate(bus);
            }
        }

        private static ConversationAsset LanternConversation(OfferingKind kind, ScriptableObject specific)
        {
            var asset = ScriptableObject.CreateInstance<ConversationAsset>();
            asset.SetCompiled(
                default,
                0,
                new[]
                {
                    ConversationNode.Beat(default, "Keeper", "Tell me what you carry.", new[] { 1 }),
                    ConversationNode.Choice(default, "I carry a wound.", "Then let the lantern lick it clean.", 2),
                    ConversationNode.Effect(default, kind, specific, 3),
                    ConversationNode.End(default),
                });
            return asset;
        }

        private static GrantStub CreateStub(string displayName, OfferingKind kind)
        {
            var offering = ScriptableObject.CreateInstance<GrantStub>();
            offering.name = displayName;
            offering.DisplayName = displayName;
            offering.Kind = kind;
            return offering;
        }

        private static CompositeOfferingPool CreatePool(GrantStub offering)
        {
            var provider = ScriptableObject.CreateInstance<StaticOfferingProvider>();
            SetField(provider, "kind", offering.Kind);
            SetField(provider, "offerings", new ScriptableObject[] { offering });
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(pool, "providers", new ScriptableObject[] { provider });
            return pool;
        }

        private static void DestroyPool(CompositeOfferingPool pool, GrantStub offering)
        {
            var providers = GetField<ScriptableObject[]>(pool, "providers");
            if (providers != null)
            {
                for (var i = 0; i < providers.Length; i++)
                {
                    Object.DestroyImmediate(providers[i]);
                }
            }

            Object.DestroyImmediate(pool);
            Object.DestroyImmediate(offering);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            var field = target.GetType().GetField(
                fieldName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            return (T)field.GetValue(target);
        }

        private sealed class FakeDialog : IConversationDialog
        {
            private System.Action<int> pending;

            public List<string> Lines { get; } = new List<string>();

            public List<string[]> Options { get; } = new List<string[]>();

            public List<string[]> Replies { get; } = new List<string[]>();

            public bool TryShow(
                string line,
                IReadOnlyList<string> options,
                IReadOnlyList<string> replies,
                System.Action<int> onChosen)
            {
                this.Lines.Add(line);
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

        private sealed class GrantStub : ScriptableObject, IOffering
        {
            public string DisplayName { get; set; } = string.Empty;

            public string Description => this.DisplayName;

            public Sprite Icon => null;

            public OfferingKind Kind { get; set; }

            public IReadOnlyList<BuildTag> Tags => System.Array.Empty<BuildTag>();

            public int ApplyCount { get; private set; }

            public bool CanOffer(IOfferingHost host) => true;

            public void Apply(IOfferingHost host)
            {
                this.ApplyCount++;
            }
        }
    }
}
