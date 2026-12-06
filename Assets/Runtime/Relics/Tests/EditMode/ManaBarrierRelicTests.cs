using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Relics;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Relics
{
    public class ManaBarrierRelicTests
    {
        private GameObject player;
        private HealthBehaviour health;
        private ManaBehaviour mana;
        private ManaBarrierModule barrier;
        private ScriptableSignalBus signalBus;
        private int damagedCount;
        private float damagedAmount;
        private int spentCount;
        private float spentAmount;

        [SetUp]
        public void SetUp()
        {
            this.player = new GameObject(nameof(ManaBarrierRelicTests));
            this.player.SetActive(false);
            this.signalBus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            this.health = this.player.AddComponent<HealthBehaviour>();
            this.mana = this.player.AddComponent<ManaBehaviour>();
            this.barrier = this.player.AddComponent<ManaBarrierModule>();
            SetField(this.health, "signalBus", this.signalBus);
            SetField(this.mana, "signalBus", this.signalBus);
            this.player.SetActive(true);

            ISignalBus bus = this.signalBus;
            bus.Subscribe<DamagedSignal>(signal =>
            {
                this.damagedCount++;
                this.damagedAmount = signal.Amount;
            });
            bus.Subscribe<SpentSignal>(signal =>
            {
                this.spentCount++;
                this.spentAmount = signal.Amount;
            });

            Assert.That(this.health.Health, Is.Not.Null);
            Assert.That(this.mana.Mana, Is.Not.Null);
            Assert.That(this.barrier.IsEnabled, Is.False);
        }

        [TearDown]
        public void TearDown()
        {
            if (this.player != null)
            {
                Object.DestroyImmediate(this.player);
            }

            if (this.signalBus != null)
            {
                Object.DestroyImmediate(this.signalBus);
            }
        }

        [Test]
        public void Apply_OwnsRelic_AndEnablesBarrier()
        {
            var inventory = new RelicInventory();
            var host = new FakeHost(inventory, this.barrier);
            var relic = CreateRelic();

            relic.Apply(host);

            Assert.That(inventory.Owns(relic), Is.True);
            Assert.That(this.barrier.IsEnabled, Is.True);

            Object.DestroyImmediate(relic);
        }

        [Test]
        public void FullSoak_SpendsMana_LeavesHealth_AndSkipsDamagedSignal()
        {
            this.barrier.Enable();

            this.health.Health.TakeDamage(null, 30f, null);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(70f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(100f));
            Assert.That(this.health.Health.IsDead, Is.False);
            Assert.That(this.spentCount, Is.EqualTo(1));
            Assert.That(this.spentAmount, Is.EqualTo(30f));
            Assert.That(this.damagedCount, Is.EqualTo(0));
        }

        [Test]
        public void PartialSoak_DrainsMana_AndDamagesHealthByRemainder()
        {
            this.barrier.Enable();
            this.mana.Mana.Current.Base = 10f;

            this.health.Health.TakeDamage(null, 30f, null);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(0f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(80f));
            Assert.That(this.health.Health.IsDead, Is.False);
            Assert.That(this.spentCount, Is.EqualTo(1));
            Assert.That(this.spentAmount, Is.EqualTo(10f));
            Assert.That(this.damagedCount, Is.EqualTo(1));
            Assert.That(this.damagedAmount, Is.EqualTo(20f));
        }

        [Test]
        public void ZeroMana_DealsFullHealthDamage_WithoutSpending()
        {
            this.barrier.Enable();
            this.mana.Mana.Current.Base = 0f;

            this.health.Health.TakeDamage(null, 25f, null);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(0f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(75f));
            Assert.That(this.spentCount, Is.EqualTo(0));
            Assert.That(this.damagedCount, Is.EqualTo(1));
            Assert.That(this.damagedAmount, Is.EqualTo(25f));
        }

        [Test]
        public void Invulnerable_ChangesNeitherPool()
        {
            this.barrier.Enable();
            this.health.Health.IsInvulnerable = true;

            this.health.Health.TakeDamage(null, 40f, null);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(100f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(100f));
            Assert.That(this.health.Health.IsDead, Is.False);
            Assert.That(this.spentCount, Is.EqualTo(0));
            Assert.That(this.damagedCount, Is.EqualTo(0));
        }

        [Test]
        public void ClearOfferingBuild_DisablesBarrier_SoNextHitDamagesHealth()
        {
            var inventory = new RelicInventory();
            var host = new FakeHost(inventory, this.barrier);
            var relic = CreateRelic();
            relic.Apply(host);
            Assert.That(this.barrier.IsEnabled, Is.True);

            RunMetaBootstrap.ClearOfferingBuild(host);

            Assert.That(this.barrier.IsEnabled, Is.False);
            Assert.That(inventory.Owns(relic), Is.False);

            this.health.Health.TakeDamage(null, 20f, null);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(100f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(80f));
            Assert.That(this.spentCount, Is.EqualTo(0));
            Assert.That(this.damagedCount, Is.EqualTo(1));
            Assert.That(this.damagedAmount, Is.EqualTo(20f));

            Object.DestroyImmediate(relic);
        }

        [Test]
        public void Mitigate_WhenDisabled_DoesNotSpend()
        {
            var remaining = this.barrier.MitigateIncomingDamage(null, 15f, null);

            Assert.That(remaining, Is.EqualTo(15f));
            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(100f));
            Assert.That(this.spentCount, Is.EqualTo(0));
        }

        private static RelicDefinition CreateRelic()
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = "mana-barrier";
            SetField(relic, "id", "mana-barrier");
            SetField(relic, "displayName", "Mana Barrier");
            SetField(
                relic,
                "description",
                "While you have mana, incoming damage drains mana instead of health.");
            SetField(relic, "effectType", RelicEffectType.ManaBarrier);
            SetField(relic, "amount", 0f);
            return relic;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class FakeHost : IOfferingHost
        {
            private readonly IRelicInventory inventory;
            private readonly IManaBarrier barrier;

            public FakeHost(IRelicInventory inventory, IManaBarrier barrier)
            {
                this.inventory = inventory;
                this.barrier = barrier;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inventoryCapability)
                {
                    capability = inventoryCapability;
                    return true;
                }

                if (this.barrier is T barrierCapability)
                {
                    capability = barrierCapability;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
