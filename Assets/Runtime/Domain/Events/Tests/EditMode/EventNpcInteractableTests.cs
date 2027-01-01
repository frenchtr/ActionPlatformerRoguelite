using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Events;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Events;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Dialogs;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Dialogs.EventDialog;
using TravisRFrench.Signals;
using UnityEngine;
using UnityEngine.TestTools;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Events
{
    public sealed class EventNpcInteractableTests
    {
        private const string RewardLine = "Tell me what you carry.";

        private const string RewardGrudge = "I carry a grudge.";

        private const string RewardWound = "I carry a wound.";

        private const string RewardNothing = "I carry nothing at all.";

        private const string RewardGrudgeReply = "A sharp thing to carry. Let it sharpen what you swing.";

        private const string RewardWoundReply = "Then let the lantern lick it clean.";

        private const string RewardNothingReply =
            "Ah. Then you have room for something borrowed. Do not ask who it belongs to.";

        [Test]
        public void TryClear_PublishesOneClear_ForThatRoom()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var roomObject = new GameObject("EventRoom");
            var npcObject = new GameObject("EventNpc");
            try
            {
                var room = roomObject.AddComponent<RoomModule>();
                room.Configure(RoomType.Event, "Event_8");
                npcObject.transform.SetParent(roomObject.transform);
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                npc.GetType()
                    .GetField("signalBus", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(npc, bus);

                var clears = 0;
                string roomId = null;
                var grantFlatGold = false;
                var suppressGold = false;
                var suppressFanfare = false;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(signal =>
                {
                    clears++;
                    roomId = signal.RoomId;
                    grantFlatGold = signal.GrantFlatGold;
                    suppressGold = signal.SuppressGoldReward;
                    suppressFanfare = signal.SuppressClearFanfare;
                });

                Assert.That(npc.TryClear(), Is.True);
                Assert.That(npc.IsCleared, Is.True);
                Assert.That(clears, Is.EqualTo(1));
                Assert.That(roomId, Is.EqualTo("Event_8"));
                Assert.That(grantFlatGold, Is.True);
                Assert.That(suppressGold, Is.False);
                Assert.That(suppressFanfare, Is.False);

                Assert.That(npc.TryClear(), Is.False);
                Assert.That(clears, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(roomObject);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void TryClear_WithoutRoom_DoesNotPublish()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var npcObject = new GameObject("EventNpc");
            try
            {
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                npc.GetType()
                    .GetField("signalBus", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(npc, bus);

                var clears = 0;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(_ => clears++);

                Assert.That(npc.TryClear(), Is.False);
                Assert.That(npc.IsCleared, Is.False);
                Assert.That(clears, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(npcObject);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void OpenDialog_DoesNotClear_ChoiceClearsOnce()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var service = ScriptableObject.CreateInstance<UIService>();
            var clock = new TimeClock();
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers, service, clock, gate);
            var dialog = CreateDialog(service);
            SetField(root, "eventDialogScreen", dialog);
            var conversation = CreateRewardConversation();

            var roomObject = new GameObject("EventRoom");
            var npcObject = new GameObject("EventNpc");
            try
            {
                var room = roomObject.AddComponent<RoomModule>();
                room.Configure(RoomType.Event, "Event_8");
                npcObject.transform.SetParent(roomObject.transform);
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                SetField(npc, "signalBus", bus);
                SetField(npc, "uiService", service);
                SetField(npc, "conversation", conversation);

                var clears = 0;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(_ => clears++);

                Assert.That(npc.TryOpenDialog(), Is.True);
                Assert.That(npc.IsCleared, Is.False);
                Assert.That(clears, Is.EqualTo(0));
                Assert.That(dialog.IsOpen, Is.True);
                Assert.That(gate.IsLocked, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(0f));
                Assert.That(dialog.OpenLine, Is.EqualTo(RewardLine));
                Assert.That(dialog.OpenOptions.Count, Is.EqualTo(3));
                Assert.That(dialog.OpenOptions[0], Is.EqualTo(RewardGrudge));
                Assert.That(dialog.OpenOptions[1], Is.EqualTo(RewardWound));
                Assert.That(dialog.OpenOptions[2], Is.EqualTo(RewardNothing));
                AssertOptionDoesNotNameTheReward(dialog.OpenOptions[0]);
                AssertOptionDoesNotNameTheReward(dialog.OpenOptions[1]);
                AssertOptionDoesNotNameTheReward(dialog.OpenOptions[2]);

                Assert.That(dialog.TryChoose(0), Is.True);
                Assert.That(clears, Is.EqualTo(0));
                Assert.That(npc.IsCleared, Is.False);
                Assert.That(dialog.IsOpen, Is.True);
                Assert.That(dialog.OpenLine, Is.EqualTo(RewardGrudgeReply));
                Assert.That(dialog.OpenOptions.Count, Is.EqualTo(1));
                Assert.That(dialog.OpenOptions[0], Is.EqualTo(EventDialogPresenter.ContinueLabel));
                Assert.That(gate.IsLocked, Is.True);
                Assert.That(Time.timeScale, Is.EqualTo(0f));
                Assert.That(dialog.TryChoose(1), Is.False);
                Assert.That(clears, Is.EqualTo(0));

                Assert.That(dialog.TryChoose(0), Is.True);
                Assert.That(clears, Is.EqualTo(1));
                Assert.That(npc.IsCleared, Is.True);
                Assert.That(dialog.IsOpen, Is.False);
                for (var frame = 0; frame < GameplayInputGate.DefaultUiReleaseHoldFrames; frame++)
                {
                    gate.Tick();
                }

                Assert.That(gate.IsLocked, Is.False);
                Assert.That(Time.timeScale, Is.EqualTo(1f));

                Assert.That(dialog.TryChoose(1), Is.False);
                Assert.That(npc.TryOpenDialog(), Is.False);
                Assert.That(clears, Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(dialog.gameObject);
                Object.DestroyImmediate(conversation);
                Object.DestroyImmediate(roomObject);
                Object.DestroyImmediate(root.gameObject);
                DestroyLayers(layers);
                Object.DestroyImmediate(gate);
                clock.Dispose();
                service.Dispose();
                Object.DestroyImmediate(service);
                Object.DestroyImmediate(bus);
                Time.timeScale = 1f;
            }
        }

        [TestCase(0, RewardGrudgeReply)]
        [TestCase(1, RewardWoundReply)]
        [TestCase(2, RewardNothingReply)]
        public void Choice_ShowsReply_ThenGrantsThatKindAndLocks(int index, string reply)
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var service = ScriptableObject.CreateInstance<UIService>();
            var clock = new TimeClock();
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers, service, clock, gate);
            var dialog = CreateDialog(service);
            SetField(root, "eventDialogScreen", dialog);

            var weapon = CreateStub("Sharpened Edge", BoonKind.WeaponUpgrade);
            var heal = CreateHeal("Mending", 25f);
            var ability = CreateStub("Quickened Focus", BoonKind.AbilityUpgrade);
            var pool = CreatePool(weapon, heal, ability);
            var rewards = CreateRewards(bus, pool);
            var conversation = CreateRewardConversation(rewards);
            var expected = index == 0 ? weapon : ability;
            var rewardName = index == 1 ? heal.DisplayName : expected.DisplayName;
            var hostObject = CreateHealHost(out var health);

            var roomObject = new GameObject("EventRoom");
            var npcObject = new GameObject("EventNpc");
            try
            {
                var room = roomObject.AddComponent<RoomModule>();
                room.Configure(RoomType.Event, "Event_8");
                npcObject.transform.SetParent(roomObject.transform);
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                SetField(npc, "signalBus", bus);
                SetField(npc, "uiService", service);
                SetField(npc, "offeringPool", pool);
                SetField(npc, "conversation", conversation);

                var clears = 0;
                BoonGrantedSignal? taken = null;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(_ => clears++);
                listener.Subscribe<BoonGrantedSignal>(signal => taken = signal);

                Assert.That(npc.TryOpenDialog(), Is.True);
                AssertOptionDoesNotNameTheReward(dialog.OpenOptions[index]);
                Assert.That(dialog.OpenOptions[index], Is.Not.EqualTo(rewardName));

                Assert.That(dialog.TryChoose(index), Is.True);
                Assert.That(dialog.IsOpen, Is.True);
                Assert.That(dialog.OpenLine, Is.EqualTo(reply));
                Assert.That(weapon.ApplyCount, Is.EqualTo(0));
                Assert.That(ability.ApplyCount, Is.EqualTo(0));
                Assert.That(health.Current.Value, Is.EqualTo(60f));
                Assert.That(taken.HasValue, Is.False);
                Assert.That(clears, Is.EqualTo(0));

                Assert.That(dialog.TryChoose(0), Is.True);
                if (index == 1)
                {
                    Assert.That(health.Current.Value, Is.GreaterThan(60f));
                    Assert.That(weapon.ApplyCount, Is.EqualTo(0));
                    Assert.That(ability.ApplyCount, Is.EqualTo(0));
                    Assert.That(taken.HasValue, Is.False);
                }
                else
                {
                    Assert.That(expected.ApplyCount, Is.EqualTo(1));
                    Assert.That(weapon.ApplyCount, Is.EqualTo(index == 0 ? 1 : 0));
                    Assert.That(ability.ApplyCount, Is.EqualTo(index == 2 ? 1 : 0));
                    Assert.That(health.Current.Value, Is.EqualTo(60f));
                    Assert.That(taken.HasValue, Is.True);
                    Assert.That(taken.Value.Source, Is.EqualTo(RunChoiceSource.Offering));
                    Assert.That(taken.Value.Id, Is.EqualTo(expected.name));
                    Assert.That(taken.Value.DisplayName, Is.EqualTo(expected.DisplayName));
                    Assert.That(taken.Value.Description, Is.EqualTo(expected.Description));
                    Assert.That(expected.ApplyCount, Is.EqualTo(1));
                }

                Assert.That(clears, Is.EqualTo(1));
                Assert.That(npc.IsCleared, Is.True);
                Assert.That(npc.TryOpenDialog(), Is.False);
                Assert.That(clears, Is.EqualTo(1));
            }
            finally
            {
                health.Dispose();
                Object.DestroyImmediate(hostObject);
                Object.DestroyImmediate(dialog.gameObject);
                Object.DestroyImmediate(roomObject);
                Object.DestroyImmediate(conversation);
                Object.DestroyImmediate(rewards);
                DestroyPool(pool);
                Object.DestroyImmediate(root.gameObject);
                DestroyLayers(layers);
                Object.DestroyImmediate(gate);
                clock.Dispose();
                service.Dispose();
                Object.DestroyImmediate(service);
                Object.DestroyImmediate(bus);
                Time.timeScale = 1f;
            }
        }

        [Test]
        public void Choice_WhenNothingCanBeDrawn_StillClearsAndLocks()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var service = ScriptableObject.CreateInstance<UIService>();
            var clock = new TimeClock();
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers, service, clock, gate);
            var dialog = CreateDialog(service);
            SetField(root, "eventDialogScreen", dialog);
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            var rewards = CreateRewards(bus, pool);
            var conversation = CreateRewardConversation(rewards);

            var roomObject = new GameObject("EventRoom");
            var npcObject = new GameObject("EventNpc");
            try
            {
                var room = roomObject.AddComponent<RoomModule>();
                room.Configure(RoomType.Event, "Event_8");
                npcObject.transform.SetParent(roomObject.transform);
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                SetField(npc, "signalBus", bus);
                SetField(npc, "uiService", service);
                SetField(npc, "offeringPool", pool);
                SetField(npc, "conversation", conversation);

                var clears = 0;
                var taken = 0;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(_ => clears++);
                listener.Subscribe<BoonGrantedSignal>(_ => taken++);

                Assert.That(npc.TryOpenDialog(), Is.True);
                Assert.That(dialog.TryChoose(1), Is.True);
                LogAssert.Expect(LogType.Warning, "[Reward] No heal offering could be drawn.");
                Assert.That(dialog.TryChoose(0), Is.True);
                Assert.That(clears, Is.EqualTo(1));
                Assert.That(taken, Is.EqualTo(0));
                Assert.That(npc.IsCleared, Is.True);
                Assert.That(npc.TryOpenDialog(), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(dialog.gameObject);
                Object.DestroyImmediate(roomObject);
                Object.DestroyImmediate(conversation);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(pool);
                Object.DestroyImmediate(root.gameObject);
                DestroyLayers(layers);
                Object.DestroyImmediate(gate);
                clock.Dispose();
                service.Dispose();
                Object.DestroyImmediate(service);
                Object.DestroyImmediate(bus);
                Time.timeScale = 1f;
            }
        }

        private static RewardService CreateRewards(ScriptableSignalBus bus, CompositeOfferingPool pool)
        {
            var rewards = ScriptableObject.CreateInstance<RewardService>();
            SetField(rewards, "signalBus", bus);
            rewards.BindPool(pool);
            RewardsAccess.Bind(rewards);
            return rewards;
        }

        private static ConversationAsset CreateRewardConversation(RewardService rewards = null)
        {
            var grudge = ConversationNode.Invoke(default, null, 3);
            var wound = ConversationNode.Invoke(default, null, 6);
            var nothing = ConversationNode.Invoke(default, null, 9);
            if (rewards != null)
            {
                grudge.Action.AddListener(rewards.GrantWeaponUpgrade);
                wound.Action.AddListener(rewards.GrantSustain);
                nothing.Action.AddListener(rewards.GrantAbilityUpgrade);
            }

            var asset = ScriptableObject.CreateInstance<ConversationAsset>();
            asset.SetCompiled(
                default,
                0,
                new[]
                {
                    ConversationNode.Beat(
                        default,
                        null,
                        RewardLine,
                        string.Empty,
                        new[] { 1, 4, 7 }),
                    ConversationNode.Choice(
                        default,
                        RewardGrudge,
                        RewardGrudgeReply,
                        2),
                    grudge,
                    ConversationNode.End(default),
                    ConversationNode.Choice(
                        default,
                        RewardWound,
                        RewardWoundReply,
                        5),
                    wound,
                    ConversationNode.End(default),
                    ConversationNode.Choice(
                        default,
                        RewardNothing,
                        RewardNothingReply,
                        8),
                    nothing,
                    ConversationNode.End(default),
                });
            return asset;
        }

        [Test]
        public void OpenDialog_WithATrade_NamesBothBoons_AcceptClearsOnce()
        {
            var owned = CreateSwapBoon("ZzNpcGive266", "Give");
            var replacement = CreateSwapBoon("ZzNpcTake266", "Take");
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var service = ScriptableObject.CreateInstance<UIService>();
            var clock = new TimeClock();
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers, service, clock, gate);
            var dialog = CreateDialog(service);
            SetField(root, "eventDialogScreen", dialog);
            var swap = ScriptableObject.CreateInstance<BoonSwapService>();
            SetField(swap, "signalBus", bus);
            var rewards = CreateRewards(bus, null);
            SetField(swap, "rewardService", rewards);
            var host = new SwapHost();
            using var tracker = new RunEndTracker(host, null, bus, null, startTimeOverride: 0f);
            swap.BindRun(host, tracker);
            BoonGrant.ApplyAsReward(owned, host, bus, RunChoiceSource.Offering);
            var pool = CreateSwapPool(owned, replacement);
            var trade = CreateBrokerTrade(swap);
            var nothing = CreateBrokerNothing();

            var roomObject = new GameObject("EventRoom");
            var npcObject = new GameObject("Broker");
            try
            {
                var room = roomObject.AddComponent<RoomModule>();
                room.Configure(RoomType.Event, "Event_4");
                npcObject.transform.SetParent(roomObject.transform);
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                SetField(npc, "signalBus", bus);
                SetField(npc, "uiService", service);
                SetField(npc, "conversation", trade);
                SetField(npc, "emptyConversation", nothing);
                SetField(npc, "swapService", swap);
                SetField(npc, "offeringPool", pool);

                var clears = 0;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(_ => clears++);

                Assert.That(npc.TryOpenDialog(), Is.True);
                Assert.That(dialog.OpenLine, Is.EqualTo("Give me ZzNpcGive266. Take ZzNpcTake266."));
                Assert.That(dialog.OpenOptions.Count, Is.EqualTo(2));
                Assert.That(dialog.OpenOptions[0], Is.EqualTo(BoonSwapChoices.Accept));
                Assert.That(dialog.OpenOptions[1], Is.EqualTo(BoonSwapChoices.Leave));
                Assert.That(clears, Is.EqualTo(0));

                Assert.That(dialog.TryChoose(0), Is.True);
                Assert.That(dialog.OpenLine, Is.EqualTo(BoonSwapChoices.AcceptReply));
                Assert.That(tracker.Build.Count, Is.EqualTo(1));
                Assert.That(dialog.TryChoose(0), Is.True);
                Assert.That(clears, Is.EqualTo(1));
                Assert.That(npc.IsCleared, Is.True);
                Assert.That(tracker.Build.Count, Is.EqualTo(1));
                Assert.That(tracker.Build[0].Id, Is.EqualTo(replacement.name));
                Assert.That(npc.TryOpenDialog(), Is.False);
            }
            finally
            {
                host.Health.Dispose();
                Object.DestroyImmediate(dialog.gameObject);
                Object.DestroyImmediate(trade);
                Object.DestroyImmediate(nothing);
                Object.DestroyImmediate(swap);
                Object.DestroyImmediate(rewards);
                DestroyPool(pool);
                Object.DestroyImmediate(roomObject);
                Object.DestroyImmediate(root.gameObject);
                DestroyLayers(layers);
                Object.DestroyImmediate(gate);
                clock.Dispose();
                service.Dispose();
                Object.DestroyImmediate(service);
                Object.DestroyImmediate(bus);
                Time.timeScale = 1f;
            }
        }

        [Test]
        public void OpenDialog_WithATrade_LeaveClearsWithoutChangingTheBuild()
        {
            var owned = CreateSwapBoon("ZzNpcKeep266", "Keep");
            var replacement = CreateSwapBoon("ZzNpcOther266", "Other");
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var service = ScriptableObject.CreateInstance<UIService>();
            var clock = new TimeClock();
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers, service, clock, gate);
            var dialog = CreateDialog(service);
            SetField(root, "eventDialogScreen", dialog);
            var swap = ScriptableObject.CreateInstance<BoonSwapService>();
            SetField(swap, "signalBus", bus);
            var rewards = CreateRewards(bus, null);
            SetField(swap, "rewardService", rewards);
            var host = new SwapHost();
            using var tracker = new RunEndTracker(host, null, bus, null, startTimeOverride: 0f);
            swap.BindRun(host, tracker);
            BoonGrant.ApplyAsReward(owned, host, bus, RunChoiceSource.Offering);
            var pool = CreateSwapPool(owned, replacement);
            var trade = CreateBrokerTrade(swap);
            var nothing = CreateBrokerNothing();

            var roomObject = new GameObject("EventRoom");
            var npcObject = new GameObject("Broker");
            try
            {
                var room = roomObject.AddComponent<RoomModule>();
                room.Configure(RoomType.Event, "Event_6");
                npcObject.transform.SetParent(roomObject.transform);
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                SetField(npc, "signalBus", bus);
                SetField(npc, "uiService", service);
                SetField(npc, "conversation", trade);
                SetField(npc, "emptyConversation", nothing);
                SetField(npc, "swapService", swap);
                SetField(npc, "offeringPool", pool);

                var clears = 0;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(_ => clears++);

                Assert.That(npc.TryOpenDialog(), Is.True);
                Assert.That(dialog.TryChoose(1), Is.True);
                Assert.That(dialog.OpenLine, Is.EqualTo(BoonSwapChoices.LeaveReply));
                Assert.That(tracker.Build.Count, Is.EqualTo(1));
                Assert.That(tracker.Build[0].Id, Is.EqualTo(owned.name));
                Assert.That(dialog.TryChoose(0), Is.True);
                Assert.That(clears, Is.EqualTo(1));
                Assert.That(npc.IsCleared, Is.True);
                Assert.That(tracker.Build.Count, Is.EqualTo(1));
                Assert.That(tracker.Build[0].Id, Is.EqualTo(owned.name));
                Assert.That(npc.TryOpenDialog(), Is.False);
            }
            finally
            {
                host.Health.Dispose();
                Object.DestroyImmediate(dialog.gameObject);
                Object.DestroyImmediate(trade);
                Object.DestroyImmediate(nothing);
                Object.DestroyImmediate(swap);
                Object.DestroyImmediate(rewards);
                DestroyPool(pool);
                Object.DestroyImmediate(roomObject);
                Object.DestroyImmediate(root.gameObject);
                DestroyLayers(layers);
                Object.DestroyImmediate(gate);
                clock.Dispose();
                service.Dispose();
                Object.DestroyImmediate(service);
                Object.DestroyImmediate(bus);
                Time.timeScale = 1f;
            }
        }

        [Test]
        public void OpenDialog_WithNothingToTrade_ClearsWithoutChangingTheBuild()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var service = ScriptableObject.CreateInstance<UIService>();
            var clock = new TimeClock();
            var gate = ScriptableObject.CreateInstance<GameplayInputGate>();
            var layers = CreateLayers();
            var root = CreateBoundRoot(layers, service, clock, gate);
            var dialog = CreateDialog(service);
            SetField(root, "eventDialogScreen", dialog);
            var swap = ScriptableObject.CreateInstance<BoonSwapService>();
            SetField(swap, "signalBus", bus);
            var host = new SwapHost();
            using var tracker = new RunEndTracker(host, null, bus, null, startTimeOverride: 0f);
            swap.BindRun(host, tracker);
            var pool = CreateSwapPool();
            var trade = CreateBrokerTrade(swap);
            var nothing = CreateBrokerNothing();

            var roomObject = new GameObject("EventRoom");
            var npcObject = new GameObject("Broker");
            try
            {
                var room = roomObject.AddComponent<RoomModule>();
                room.Configure(RoomType.Event, "Event_5");
                npcObject.transform.SetParent(roomObject.transform);
                npcObject.AddComponent<BoxCollider>();
                var npc = npcObject.AddComponent<EventNpcInteractable>();
                SetField(npc, "signalBus", bus);
                SetField(npc, "uiService", service);
                SetField(npc, "conversation", trade);
                SetField(npc, "emptyConversation", nothing);
                SetField(npc, "swapService", swap);
                SetField(npc, "offeringPool", pool);

                var clears = 0;
                ISignalBus listener = bus;
                listener.Subscribe<RoomClearedSignal>(_ => clears++);

                Assert.That(npc.TryOpenDialog(), Is.True);
                Assert.That(dialog.OpenLine, Is.EqualTo(BoonSwapChoices.NothingLine));
                Assert.That(dialog.TryChoose(0), Is.True);
                Assert.That(clears, Is.EqualTo(1));
                Assert.That(tracker.Build.Count, Is.EqualTo(0));
                Assert.That(npc.TryOpenDialog(), Is.False);
            }
            finally
            {
                host.Health.Dispose();
                Object.DestroyImmediate(dialog.gameObject);
                Object.DestroyImmediate(trade);
                Object.DestroyImmediate(nothing);
                Object.DestroyImmediate(swap);
                DestroyPool(pool);
                Object.DestroyImmediate(roomObject);
                Object.DestroyImmediate(root.gameObject);
                DestroyLayers(layers);
                Object.DestroyImmediate(gate);
                clock.Dispose();
                service.Dispose();
                Object.DestroyImmediate(service);
                Object.DestroyImmediate(bus);
                Time.timeScale = 1f;
            }
        }

        private static BoonTemplate CreateSwapBoon(string assetName, string displayName)
        {
            _ = displayName;
            var effect = ScriptableObject.CreateInstance<ModifyStatEffectTemplate>();
            SetField(effect, "statTarget", EffectStatTarget.MaximumHealth);
            SetField(effect, "mode", ModifierStackingMode.Additive);
            SetField(effect, "value", 1f);
            var boon = ScriptableObject.CreateInstance<BoonTemplate>();
            boon.name = assetName;
            SetField(boon, "kind", BoonKind.StatUpgrade);
            SetField(boon, "effects", new EffectTemplate[] { effect });
            return boon;
        }

        private static CompositeOfferingPool CreateSwapPool(params BoonTemplate[] boons)
        {
            var provider = ScriptableObject.CreateInstance<StaticBoonProvider>();
            SetField(provider, "kind", BoonKind.StatUpgrade);
            SetField(provider, "offerings", boons);
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(pool, "providers", new ScriptableObject[] { provider });
            return pool;
        }

        private static ConversationAsset CreateBrokerTrade(BoonSwapService swap)
        {
            var invoke = ConversationNode.Invoke(default, null, ConversationNode.None);
            invoke.Action.AddListener(swap.Commit);
            var asset = ScriptableObject.CreateInstance<ConversationAsset>();
            asset.SetCompiled(
                default,
                0,
                new[]
                {
                    ConversationNode.Beat(
                        default,
                        null,
                        BoonSwapChoices.Line,
                        string.Empty,
                        new[] { 1, 3 }),
                    ConversationNode.Choice(
                        default,
                        BoonSwapChoices.Accept,
                        BoonSwapChoices.AcceptReply,
                        2),
                    invoke,
                    ConversationNode.Choice(
                        default,
                        BoonSwapChoices.Leave,
                        BoonSwapChoices.LeaveReply,
                        ConversationNode.None),
                });
            return asset;
        }

        private static ConversationAsset CreateBrokerNothing()
        {
            var asset = ScriptableObject.CreateInstance<ConversationAsset>();
            asset.SetCompiled(
                default,
                0,
                new[]
                {
                    ConversationNode.Beat(
                        default,
                        null,
                        BoonSwapChoices.NothingLine,
                        string.Empty,
                        System.Array.Empty<int>()),
                });
            return asset;
        }

        private static void AssertOptionDoesNotNameTheReward(string option)
        {
            var text = option.ToLowerInvariant();
            Assert.That(text, Does.Not.Contain("weapon"));
            Assert.That(text, Does.Not.Contain("ability"));
            Assert.That(text, Does.Not.Contain("sustain"));
            Assert.That(text, Does.Not.Contain("upgrade"));
            Assert.That(text, Does.Not.Contain("heal"));
        }

        private static EventRewardStub CreateStub(string displayName, BoonKind kind)
        {
            var offering = ScriptableObject.CreateInstance<EventRewardStub>();
            offering.name = displayName;
            offering.DisplayName = displayName;
            offering.Description = displayName + " description";
            offering.Kind = kind;
            return offering;
        }

        private static HealOffering CreateHeal(string displayName, float amount)
        {
            var heal = ScriptableObject.CreateInstance<HealOffering>();
            heal.name = displayName;
            SetField(heal, "displayName", displayName);
            SetField(heal, "description", displayName + " description");
            SetField(heal, "effectType", OfferingEffectType.Heal);
            SetField(heal, "amount", amount);
            return heal;
        }

        private static GameObject CreateHealHost(out Health health)
        {
            var hostObject = new GameObject("RewardHost");
            var host = hostObject.AddComponent<RunHostBehaviour>();
            var hasHealth = new EventHasHealth();
            health = new Health(hasHealth, null, 100f);
            health.TakeDamage(null, 40f, null);
            hasHealth.Health = health;
            host.Register<IHasHealth>(hasHealth);
            return hostObject;
        }

        private static CompositeOfferingPool CreatePool(
            EventRewardStub weapon,
            HealOffering heal,
            EventRewardStub ability)
        {
            var boons = ScriptableObject.CreateInstance<StaticBoonProvider>();
            SetField(boons, "kind", BoonKind.WeaponUpgrade);
            SetField(boons, "offerings", new ScriptableObject[] { weapon, ability });
            var heals = ScriptableObject.CreateInstance<OfferingPool>();
            SetField(heals, "offerings", new ScriptableObject[] { heal });
            var providers = new ScriptableObject[] { boons, heals };

            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(pool, "providers", providers);
            return pool;
        }

        private static void DestroyPool(CompositeOfferingPool pool)
        {
            if (pool == null)
            {
                return;
            }

            var providers = pool.GetType()
                .GetField("providers", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(pool) as ScriptableObject[];
            if (providers != null)
            {
                for (var i = 0; i < providers.Length; i++)
                {
                    var provider = providers[i];
                    if (provider == null)
                    {
                        continue;
                    }

                    var offerings = provider.GetType()
                        .GetField("offerings", BindingFlags.Instance | BindingFlags.NonPublic)
                        ?.GetValue(provider) as ScriptableObject[];
                    if (offerings != null)
                    {
                        for (var j = 0; j < offerings.Length; j++)
                        {
                            if (offerings[j] != null)
                            {
                                Object.DestroyImmediate(offerings[j]);
                            }
                        }
                    }

                    Object.DestroyImmediate(provider);
                }
            }

            Object.DestroyImmediate(pool);
        }

        private static UIRoot CreateBoundRoot(
            Dictionary<UILayerId, UILayer> layers,
            UIService service,
            TimeClock clock,
            GameplayInputGate gate)
        {
            var go = new GameObject("UIRoot", typeof(UIRoot));
            var root = go.GetComponent<UIRoot>();
            var controller = new UIController(layers, clock, gate);
            SetField(root, "controller", controller);
            service.Initialize(root);
            return root;
        }

        private static EventDialogScreen CreateDialog(UIService service)
        {
            var go = new GameObject("EventDialog", typeof(RectTransform));
            go.SetActive(false);
            var view = go.AddComponent<EventDialogView>();
            var screen = go.AddComponent<EventDialogScreen>();
            SetField(screen, "view", view);
            SetField(screen, "uiService", service);
            SetField(typeof(UIScreen), screen, "pausesGameplay", true);
            return screen;
        }

        private static Dictionary<UILayerId, UILayer> CreateLayers()
        {
            var map = new Dictionary<UILayerId, UILayer>();
            foreach (UILayerId id in System.Enum.GetValues(typeof(UILayerId)))
            {
                var go = new GameObject(id.ToString(), typeof(RectTransform), typeof(UILayer));
                var layer = go.GetComponent<UILayer>();
                layer.Configure(id, null);
                map[id] = layer;
            }

            return map;
        }

        private static void DestroyLayers(Dictionary<UILayerId, UILayer> layers)
        {
            foreach (var layer in layers.Values)
            {
                if (layer != null)
                {
                    Object.DestroyImmediate(layer.gameObject);
                }
            }
        }

        private static void SetField(object target, string fieldName, object value)
        {
            SetField(target.GetType(), target, fieldName, value);
        }

        private static void SetField(System.Type type, object target, string fieldName, object value)
        {
            while (type != null)
            {
                var field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }

                type = type.BaseType;
            }

            Assert.Fail($"Missing field {fieldName}.");
        }
    }

    public sealed class EventRewardStub : ScriptableObject, IBoon
    {
        public string Id => this.name;

        public string DisplayName { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public Sprite Icon => null;

        public BoonKind Kind { get; set; }

        public IReadOnlyList<BuildTag> Tags => System.Array.Empty<BuildTag>();

        public int ApplyCount { get; private set; }

        public bool CanApply(IRunHost host) => true;

        public void Apply(IRunHost host)
        {
            this.ApplyCount++;
        }
    }

    public sealed class EventHasHealth : IHasHealth
    {
        public IHealth Health { get; set; }
    }

    public sealed class SwapHost : IRunHost, IHasHealth
    {
        private readonly System.Collections.Generic.Dictionary<System.Type, object> capabilities = new();

        public SwapHost()
        {
            this.Health = new Health(this, null, 100f);
            this.capabilities[typeof(IHasHealth)] = this;
            this.capabilities[typeof(ITakenBoons)] = new TakenBoonSet();
            this.capabilities[typeof(ITakenHeals)] = new TakenHealSet();
            this.capabilities[typeof(IBoonInstances)] = new BoonInstanceSet();
        }

        public Health Health { get; }

        IHealth IHasHealth.Health => this.Health;

        public bool TryGet<T>(out T capability)
            where T : class
        {
            if (this.capabilities.TryGetValue(typeof(T), out var value))
            {
                capability = (T)value;
                return true;
            }

            capability = null;
            return false;
        }
    }
}
