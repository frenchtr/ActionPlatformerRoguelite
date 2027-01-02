using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons.Relics
{
    public class ManaBarrierRelicTests
    {
        private GameObject player;
        private HealthBehaviour health;
        private ManaBehaviour mana;
        private ConditionBank bank;
        private ScriptableSignalBus signalBus;
        private ConditionTemplate template;
        private readonly System.Collections.Generic.List<Object> created = new();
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
            this.bank = this.player.AddComponent<ConditionBank>();
            SetField(this.health, "signalBus", this.signalBus);
            SetField(this.mana, "signalBus", this.signalBus);
            InvokeMessage(this.health, "Awake");
            InvokeMessage(this.mana, "Awake");
            InvokeMessage(this.health, "Start");
            InvokeMessage(this.mana, "Start");
            this.damagedCount = 0;
            this.damagedAmount = 0f;
            this.spentCount = 0;
            this.spentAmount = 0f;
            this.player.SetActive(true);

            this.template = ScriptableObject.CreateInstance<ConditionTemplate>();
            SetField(this.template, "displayName", "Mana Barrier");
            SetField(this.template, "duration", 0f);
            SetField(this.template, "maxStacks", 1);
            SetField(this.template, "persistsUntilRemoved", true);
            var mitigate = ScriptableObject.CreateInstance<DamageMitigatorEffectTemplate>();
            var clear = ScriptableObject.CreateInstance<RemoveDamageMitigatorEffectTemplate>();
            this.created.Add(mitigate);
            this.created.Add(clear);
            SetField(
                this.template,
                "onAppliedEntries",
                new[] { new EffectEntry(mitigate, 1f) });
            SetField(
                this.template,
                "onRemovedEntries",
                new[] { new EffectEntry(clear, 0f) });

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
            Assert.That(this.bank.Conditions.Count, Is.EqualTo(0));
        }

        [TearDown]
        public void TearDown()
        {
            if (this.player != null)
            {
                Object.DestroyImmediate(this.player);
            }

            if (this.template != null)
            {
                Object.DestroyImmediate(this.template);
            }

            for (var i = 0; i < this.created.Count; i++)
            {
                if (this.created[i] != null)
                {
                    Object.DestroyImmediate(this.created[i]);
                }
            }

            if (this.signalBus != null)
            {
                Object.DestroyImmediate(this.signalBus);
            }
        }

        [Test]
        public void Apply_OwnsRelic_AndAppliesPersistentBarrier()
        {
            var inventory = new RelicInventory();
            var host = new FakeHost(inventory, this.bank);
            var relic = this.CreateRelic();

            relic.Apply(host);

            Assert.That(inventory.Owns(relic), Is.True);
            Assert.That(this.bank.Count(this.template), Is.EqualTo(1));

            this.bank.Tick(100f);
            Assert.That(this.bank.Count(this.template), Is.EqualTo(1));

            Object.DestroyImmediate(relic);
        }

        [Test]
        public void HalfSoak_SpendsHalfTheHit_AndDamagesHealthByTheRest()
        {
            this.ApplyBarrier();
            this.bank.Tick(30f);

            this.health.Health.TakeDamage(null, 30f, null);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(85f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(85f));
            Assert.That(this.health.Health.IsDead, Is.False);
            Assert.That(this.spentCount, Is.EqualTo(1));
            Assert.That(this.spentAmount, Is.EqualTo(15f));
            Assert.That(this.damagedCount, Is.EqualTo(1));
            Assert.That(this.damagedAmount, Is.EqualTo(15f));
        }

        [Test]
        public void PartialSoak_DrainsMana_AndDamagesHealthByRemainder()
        {
            this.ApplyBarrier();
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
            this.ApplyBarrier();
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
            this.ApplyBarrier();
            this.health.Health.IsInvulnerable = true;

            this.health.Health.TakeDamage(null, 40f, null);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(100f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(100f));
            Assert.That(this.health.Health.IsDead, Is.False);
            Assert.That(this.spentCount, Is.EqualTo(0));
            Assert.That(this.damagedCount, Is.EqualTo(0));
        }

        [Test]
        public void DirectSpends_AreNotSoaked()
        {
            this.ApplyBarrier();

            this.mana.Mana.Spend(null, 15f);
            this.health.Health.Spend(null, 12f);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(85f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(88f));
            Assert.That(this.spentCount, Is.EqualTo(1));
            Assert.That(this.spentAmount, Is.EqualTo(15f));
            Assert.That(this.damagedCount, Is.EqualTo(0));
        }

        [Test]
        public void ClearBoonBuild_RemovesBarrierWithoutDispel_SoNextHitDamagesHealth()
        {
            var inventory = new RelicInventory();
            var host = new FakeHost(inventory, this.bank);
            var relic = this.CreateRelic();
            relic.Apply(host);
            Assert.That(this.bank.Conditions.Count, Is.EqualTo(1));

            BoonBuild.Clear(BoonBuildParts.FromHost(host));

            Assert.That(this.bank.Conditions.Count, Is.EqualTo(0));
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
        public void Dispel_SoaksDuringTheStrip_ThenTheNextHitDamagesHealth()
        {
            var hitDuringDispel = ScriptableObject.CreateInstance<HitDuringDispelEffectTemplate>();
            hitDuringDispel.Health = this.health.Health;
            SetField(
                this.template,
                "onDispelledEntries",
                new[] { new EffectEntry(hitDuringDispel, 0f) });
            this.ApplyBarrier();

            Assert.That(this.bank.Dispel(this.bank.Conditions[0]), Is.True);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(85f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(85f));
            Assert.That(this.spentCount, Is.EqualTo(1));
            Assert.That(this.spentAmount, Is.EqualTo(15f));
            Assert.That(this.damagedCount, Is.EqualTo(1));
            Assert.That(this.damagedAmount, Is.EqualTo(15f));
            Assert.That(this.bank.Conditions.Count, Is.EqualTo(0));

            this.health.Health.TakeDamage(null, 20f, null);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(85f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(65f));
            Assert.That(this.spentCount, Is.EqualTo(1));
            Assert.That(this.damagedCount, Is.EqualTo(2));
            Assert.That(this.damagedAmount, Is.EqualTo(20f));

            Object.DestroyImmediate(hitDuringDispel);
        }

        [Test]
        public void UnconfiguredTemplate_AppliesWithoutSoaking()
        {
            var blank = ScriptableObject.CreateInstance<ConditionTemplate>();
            SetField(blank, "duration", 0f);
            SetField(blank, "maxStacks", 1);
            SetField(blank, "persistsUntilRemoved", true);

            var inventory = new RelicInventory();
            var relic = this.CreateRelic(blank);
            relic.Apply(new FakeHost(inventory, this.bank));
            this.bank.Tick(30f);
            this.health.Health.TakeDamage(null, 30f, null);

            Assert.That(this.bank.Conditions.Count, Is.EqualTo(1));
            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(100f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(70f));
            Assert.That(this.spentCount, Is.EqualTo(0));
            Assert.That(this.damagedCount, Is.EqualTo(1));
            Assert.That(this.damagedAmount, Is.EqualTo(30f));

            Object.DestroyImmediate(relic);
            Object.DestroyImmediate(blank);
        }

        [Test]
        public void MissingTemplate_DoesNothingAndLogsOneEditorError()
        {
            var inventory = new RelicInventory();
            var relic = this.CreateRelic(null, false);
            UnityEngine.TestTools.LogAssert.Expect(
                UnityEngine.LogType.Error,
                TravisRFrench.ActionPlatformerRoguelite.Domain.Effects.EnableManaBarrierEffect.MissingTemplateError);
            relic.Apply(new FakeHost(inventory, this.bank));
            this.bank.Tick(30f);
            this.health.Health.TakeDamage(null, 30f, null);

            Assert.That(this.bank.Conditions.Count, Is.EqualTo(0));
            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(100f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(70f));
            Assert.That(this.spentCount, Is.EqualTo(0));
            Assert.That(this.damagedCount, Is.EqualTo(1));
            Assert.That(this.damagedAmount, Is.EqualTo(30f));

            Object.DestroyImmediate(relic);
        }

        [Test]
        public void WithoutCondition_HitDoesNotSpendMana()
        {
            this.health.Health.TakeDamage(null, 15f, null);

            Assert.That(this.mana.Mana.Current.Value, Is.EqualTo(100f));
            Assert.That(this.health.Health.Current.Value, Is.EqualTo(85f));
            Assert.That(this.spentCount, Is.EqualTo(0));
            Assert.That(this.damagedCount, Is.EqualTo(1));
        }

        private void ApplyBarrier()
        {
            this.bank.Apply(this.template, this.player, this.player, 0.5f);
        }

        private RelicDefinition CreateRelic(ConditionTemplate acquired = null, bool assignAcquired = true)
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = "mana-barrier";
            SetField(relic, "id", "mana-barrier");
            SetField(relic, "displayName", "Mana Barrier");
            SetField(
                relic,
                "description",
                "While you have mana, half of each hit is paid from mana.");
            var effect = ScriptableObject.CreateInstance<EnableManaBarrierEffectTemplate>();
            this.created.Add(effect);
            if (assignAcquired)
            {
                SetField(effect, "conditionTemplate", acquired != null ? acquired : this.template);
            }

            SetField(relic, "rankMode", BoonRankMode.Absolute);
            SetField(relic, "rankValues", new[] { 0.5f });
            SetField(relic, "effects", new EffectTemplate[] { effect });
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

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private sealed class FakeHost : IRunHost
        {
            private readonly IRelicInventory inventory;
            private readonly IConditionBank bank;

            public FakeHost(IRelicInventory inventory, IConditionBank bank)
            {
                this.inventory = inventory;
                this.bank = bank;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inventoryCapability)
                {
                    capability = inventoryCapability;
                    return true;
                }

                if (this.bank is T bankCapability)
                {
                    capability = bankCapability;
                    return true;
                }

                capability = null;
                return false;
            }
        }

        private sealed class HitDuringDispelEffectTemplate : EffectTemplate
        {
            public Health Health;

            public override IEffect Create(EffectContext context)
            {
                return new HitDuringDispelEffect(context, this.Health);
            }
        }

        private sealed class HitDuringDispelEffect : Effect
        {
            private readonly Health health;

            public HitDuringDispelEffect(EffectContext context, Health health)
                : base(context)
            {
                this.health = health;
            }

            protected override void InvokeEffect()
            {
                this.health.TakeDamage(null, 30f, null);
            }
        }
    }
}
