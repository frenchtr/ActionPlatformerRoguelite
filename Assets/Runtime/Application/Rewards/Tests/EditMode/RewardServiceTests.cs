using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.TestTools;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rewards
{
    public sealed class RewardServiceTests
    {
        [Test]
        public void Asset_BindsTheMetaCurrencyWallet()
        {
            var rewards = AssetDatabase.LoadAssetAtPath<RewardService>(
                "Assets/Runtime/Content/Rewards/Reward Service.asset");
            var wallet = AssetDatabase.LoadAssetAtPath<MetaCurrencyWallet>(
                "Assets/Runtime/Content/Homes/Meta Currency Wallet.asset");
            Assert.That(rewards, Is.Not.Null);
            Assert.That(wallet, Is.Not.Null);

            var serialized = new SerializedObject(rewards);
            Assert.That(
                serialized.FindProperty("metaCurrency").objectReferenceValue,
                Is.SameAs(wallet));
        }

        [Test]
        public void GrantWeaponUpgrade_DrawsThatKind_AndDoesNotClearTheRoom()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var offering = CreateStub("Sharpened Edge", BoonKind.WeaponUpgrade);
            var pool = CreatePool(offering);
            var rewards = CreateService(bus, pool);
            var clears = 0;
            BoonGrantedSignal? taken = null;
            ISignalBus listener = bus;
            listener.Subscribe<RoomClearedSignal>(_ => clears++);
            listener.Subscribe<BoonGrantedSignal>(signal => taken = signal);

            try
            {
                rewards.GrantWeaponUpgrade();

                Assert.That(offering.ApplyCount, Is.EqualTo(1));
                Assert.That(taken.HasValue, Is.True);
                Assert.That(taken.Value.DisplayName, Is.EqualTo("Sharpened Edge"));
                Assert.That(taken.Value.Source, Is.EqualTo(RunChoiceSource.Offering));
                Assert.That(clears, Is.EqualTo(0));
            }
            finally
            {
                DestroyPool(pool, offering);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void GrantChoice_AppliesThePick_AndPublishesTheRequestedSource()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var offering = CreateStub("Shop Relic", BoonKind.Relic);
            var rewards = CreateService(bus, null);
            BoonGrantedSignal? taken = null;
            ISignalBus listener = bus;
            listener.Subscribe<BoonGrantedSignal>(signal => taken = signal);
            var host = new FakeHost();

            try
            {
                Assert.That(
                    rewards.Grant(OfferingChoice.FromBoon(offering), host, RunChoiceSource.Shop, bus),
                    Is.True);
                Assert.That(offering.ApplyCount, Is.EqualTo(1));
                Assert.That(taken.HasValue, Is.True);
                Assert.That(taken.Value.DisplayName, Is.EqualTo("Shop Relic"));
                Assert.That(taken.Value.Source, Is.EqualTo(RunChoiceSource.Shop));
            }
            finally
            {
                Object.DestroyImmediate(offering);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void GrantSpecific_SkipsThePool()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var pooled = CreateStub("Pooled", BoonKind.StatUpgrade);
            var specific = CreateStub("Promised", BoonKind.WeaponUpgrade);
            var pool = CreatePool(pooled);
            var rewards = CreateService(bus, pool);

            try
            {
                rewards.Grant(specific);

                Assert.That(specific.ApplyCount, Is.EqualTo(1));
                Assert.That(pooled.ApplyCount, Is.EqualTo(0));
            }
            finally
            {
                DestroyPool(pool, pooled);
                Object.DestroyImmediate(specific);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void GrantFromPool_DrawsThatPool_AndLeavesTheBoundPool()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var bound = CreateStub("Room Sustain", BoonKind.StatUpgrade);
            var letter = CreateStub("Sealed Record", BoonKind.Relic);
            var roomPool = CreatePool(bound);
            var letterPool = CreatePool(letter);
            var rewards = CreateService(bus, roomPool);

            try
            {
                rewards.GrantFromPool(letterPool);

                Assert.That(letter.ApplyCount, Is.EqualTo(1));
                Assert.That(bound.ApplyCount, Is.EqualTo(0));
            }
            finally
            {
                DestroyPool(letterPool, letter);
                DestroyPool(roomPool, bound);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void GrantGold_AddsToThePlayer_AndIgnoresANonPositiveAmount()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var rewards = CreateService(bus, null);
            var player = BindPlayer(rewards, out var root);

            try
            {
                rewards.GrantGold(0);
                rewards.GrantGold(-4);
                Assert.That(player.GoldWallet.Balance, Is.EqualTo(0));

                rewards.GrantGold(35);
                Assert.That(player.GoldWallet.Balance, Is.EqualTo(35));
            }
            finally
            {
                DestroyPlayer(rewards, root);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void GrantExperience_AddsToThePlayer()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var rewards = CreateService(bus, null);
            BindPlayer(rewards, out var root);
            var experience = root.GetComponent<ExperienceBehaviour>();

            try
            {
                rewards.GrantExperience(40f);
                Assert.That(experience.Experience.Current.Base, Is.EqualTo(40f));
            }
            finally
            {
                DestroyPlayer(rewards, root);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void GrantMetaCurrency_AddsToTheWallet()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var wallet = ScriptableObject.CreateInstance<MetaCurrencyWallet>();
            var rewards = CreateService(bus, null);
            SetField(rewards, "metaCurrency", wallet);

            try
            {
                rewards.GrantMetaCurrency(7);
                Assert.That(wallet.Balance, Is.EqualTo(7));
            }
            finally
            {
                Object.DestroyImmediate(wallet);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void InflictDamage_ReducesHealth()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var rewards = CreateService(bus, null);
            var player = BindPlayer(rewards, out var root);

            try
            {
                rewards.InflictDamage(15f);
                Assert.That(player.Health.Health.Current.Base, Is.EqualTo(85f));
            }
            finally
            {
                DestroyPlayer(rewards, root);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void ApplyCondition_AppliesTheTemplate()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var rewards = CreateService(bus, null);
            BindPlayer(rewards, out var root);
            var condition = ConditionTemplate.CreateRuntime("marked", "Marked", 5f, 1, false, default);
            var bank = root.GetComponent<ConditionBank>();

            try
            {
                rewards.ApplyCondition(condition);
                Assert.That(bank.Conditions.Count, Is.EqualTo(1));
                Assert.That(bank.Conditions[0].Template.Id, Is.EqualTo("marked"));
            }
            finally
            {
                Object.DestroyImmediate(condition);
                DestroyPlayer(rewards, root);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void OneInvoke_CanGrantGoldAndAnOffering()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var offering = CreateStub("Savings", BoonKind.Relic);
            var pool = CreatePool(offering);
            var rewards = CreateService(bus, null);
            var player = BindPlayer(rewards, out var root);
            var action = new UnityEvent();
            UnityEventTools.AddIntPersistentListener(action, rewards.GrantGold, 20);
            UnityEventTools.AddObjectPersistentListener(action, rewards.GrantFromPool, pool);
            action.SetPersistentListenerState(0, UnityEventCallState.EditorAndRuntime);
            action.SetPersistentListenerState(1, UnityEventCallState.EditorAndRuntime);

            try
            {
                action.Invoke();
                Assert.That(player.GoldWallet.Balance, Is.EqualTo(20));
                Assert.That(offering.ApplyCount, Is.EqualTo(1));
            }
            finally
            {
                DestroyPool(pool, offering);
                DestroyPlayer(rewards, root);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void MissingPlayer_DoesNotGrantGold()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var rewards = CreateService(bus, null);
            RunGoldAccess.Clear();
            LogAssert.Expect(LogType.Warning, "[Reward] No player gold to grant.");

            try
            {
                rewards.GrantGold(10);
            }
            finally
            {
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void MissingPool_DoesNotGrant()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var rewards = CreateService(bus, null);
            var taken = 0;
            ISignalBus listener = bus;
            listener.Subscribe<BoonGrantedSignal>(_ => taken++);
            LogAssert.Expect(LogType.Warning, "[Reward] No pool to draw WeaponUpgrade.");

            try
            {
                rewards.GrantWeaponUpgrade();
                Assert.That(taken, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        [Test]
        public void EmptyDraw_DoesNotGrant()
        {
            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            var rewards = CreateService(bus, pool);
            var taken = 0;
            ISignalBus listener = bus;
            listener.Subscribe<BoonGrantedSignal>(_ => taken++);
            LogAssert.Expect(LogType.Warning, "[Reward] No Relic boon could be drawn.");

            try
            {
                rewards.GrantRelic();
                Assert.That(taken, Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(pool);
                Object.DestroyImmediate(rewards);
                Object.DestroyImmediate(bus);
            }
        }

        private static RewardService CreateService(ScriptableSignalBus bus, CompositeOfferingPool pool)
        {
            var rewards = ScriptableObject.CreateInstance<RewardService>();
            SetField(rewards, "signalBus", bus);
            rewards.BindPool(pool);
            return rewards;
        }

        private static RewardPlayer BindPlayer(RewardService rewards, out GameObject root)
        {
            root = new GameObject(nameof(RewardServiceTests));
            var health = root.AddComponent<HealthBehaviour>();
            var wallet = root.AddComponent<GoldWalletBehaviour>();
            var experience = root.AddComponent<ExperienceBehaviour>();
            root.AddComponent<ConditionBank>();
            if (health.Health == null)
            {
                InvokeMessage(health, "Awake");
            }

            if (experience.Experience == null)
            {
                InvokeMessage(experience, "Awake");
            }

            var player = new RewardPlayer(root.transform, health, wallet);
            var service = ScriptableObject.CreateInstance<ScriptablePlayerService>();
            service.Bind(player);
            SetField(rewards, "playerService", service);
            RunGoldAccess.Bind(wallet, wallet);
            return player;
        }

        private static RewardStub CreateStub(string displayName, BoonKind kind)
        {
            var offering = ScriptableObject.CreateInstance<RewardStub>();
            offering.name = displayName;
            offering.DisplayName = displayName;
            offering.Kind = kind;
            return offering;
        }

        private static CompositeOfferingPool CreatePool(RewardStub offering)
        {
            var provider = ScriptableObject.CreateInstance<StaticBoonProvider>();
            SetField(provider, "kind", offering.Kind);
            SetField(provider, "offerings", new ScriptableObject[] { offering });
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(pool, "providers", new ScriptableObject[] { provider });
            return pool;
        }

        private static void DestroyPool(CompositeOfferingPool pool, RewardStub offering)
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

        private static void InvokeMessage(Object target, string method)
        {
            var message = target.GetType().GetMethod(
                method,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            message?.Invoke(target, null);
        }

        private static void DestroyPlayer(RewardService rewards, GameObject root)
        {
            var service = GetField<ScriptablePlayerService>(rewards, "playerService");
            if (service != null)
            {
                Object.DestroyImmediate(service);
            }

            if (root != null)
            {
                var wallet = root.GetComponent<GoldWalletBehaviour>();
                if (wallet != null)
                {
                    RunGoldAccess.Unbind(wallet);
                }

                Object.DestroyImmediate(root);
            }
        }

        private sealed class RewardPlayer : IPlayer
        {
            public RewardPlayer(Transform root, HealthBehaviour health, GoldWalletBehaviour wallet)
            {
                this.Root = root;
                this.Health = health;
                this.GoldWallet = wallet;
            }

            public Transform Root { get; }

            public bool IsDefeated =>
                this.Health != null && this.Health.Health != null && this.Health.Health.IsDead;

            public HealthBehaviour Health { get; }

            public GoldWalletBehaviour GoldWallet { get; }
        }

        private sealed class FakeHost : IRunHost
        {
            public bool TryGet<T>(out T service) where T : class
            {
                service = null;
                return false;
            }
        }

        private sealed class RewardStub : ScriptableObject, IBoon
        {
            public string Id => this.name;

            public string DisplayName { get; set; } = string.Empty;

            public string Description => this.DisplayName;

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
    }
}
