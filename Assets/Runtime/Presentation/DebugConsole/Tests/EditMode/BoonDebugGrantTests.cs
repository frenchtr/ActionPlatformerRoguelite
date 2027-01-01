using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;
using HealthState = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
{
    public class BoonDebugGrantTests
    {
        private readonly List<Object> created = new();

        [TearDown]
        public void TearDown()
        {
            for (var i = 0; i < this.created.Count; i++)
            {
                if (this.created[i] != null)
                {
                    Object.DestroyImmediate(this.created[i]);
                }
            }

            this.created.Clear();
        }

        [Test]
        public void Catalog_MatchesIdAndUniqueDisplayName_AndRejectsDuplicates()
        {
            var offering = this.CreateMaxHealth("ZzAsset212", "Zz Heart 212", 10f, false);
            Assert.That(BoonDebugCatalog.TryResolve("zzasset212", out var byId, out _), Is.True);
            Assert.That(byId, Is.SameAs(offering));
            Assert.That(BoonDebugCatalog.TryResolve("ZzAsset212", out var byName, out _), Is.True);
            Assert.That(byName, Is.SameAs(offering));

            var described = BoonDebugCatalog.Describe("zzasset212");
            Assert.That(described, Does.Contain("ZzAsset212"));
            Assert.That(described, Does.Contain("[MaxHealth]"));
            Assert.That(BoonDebugCatalog.Describe("zzz-no-such-offering-212"), Is.EqualTo("boons: (none)"));

            var heal = this.CreateSustain("ZzHeal212", "Zz Heal 212", OfferingEffectType.Heal, 10f, true);
            Assert.That(BoonDebugCatalog.TryResolve(heal.name, out _, out var healError), Is.False);
            Assert.That(healError, Does.Contain("not found"));

            this.CreateMaxHealth("ZzDup212", "Zz Dup A", 1f, false);
            this.CreateMaxHealth("ZzDup212", "Zz Dup B", 1f, false);
            Assert.That(BoonDebugCatalog.TryResolve("ZzDup212", out _, out var error), Is.False);
            Assert.That(error, Does.Contain("matches"));
        }

        [Test]
        public void Add_StatUpgrade_PublishesAndStacks_RemoveLeavesOneStackAndMetaModifier()
        {
            var offering = this.CreateStatUpgrade("ZzBulk212", 10f);
            var meta = this.Track(ScriptableObject.CreateInstance<MetaUpgradeDefinition>());
            meta.name = "ZzMeta212";
            var host = new Host(current: 80f, maximum: 100f);
            host.Health.Maximum.AddModifier(new StatModifier(
                new PriorityModifierGroup(0),
                ModifierStackingMode.Additive,
                20f,
                meta));
            var bus = new SignalBus();
            var takenSignals = 0;
            bus.Subscribe<BoonGrantedSignal>(_ => takenSignals++);
            using var tracker = this.Tracker(bus);

            Assert.That(BoonDebugGrant.Add(host, bus, "zzbulk212"), Is.EqualTo("Added 'ZzBulk212'."));
            Assert.That(BoonDebugGrant.Add(host, bus, offering.name), Is.EqualTo("Added 'ZzBulk212'."));

            Assert.That(takenSignals, Is.EqualTo(2));
            Assert.That(tracker.Build.Count, Is.EqualTo(2));
            Assert.That(host.Health.Maximum.Value, Is.EqualTo(140f).Within(0.001f));
            Assert.That(ModifiersFrom(host.Health.Maximum, offering), Is.EqualTo(2));
            Assert.That(BoonDebugGrant.DescribeBuild(tracker), Does.Contain("ZzBulk212"));

            var removed = BoonDebugGrant.Remove(host, tracker, "ZzBulk212", baselineMaxHp: 100f);

            Assert.That(removed, Is.EqualTo("Removed 'ZzBulk212'."));
            Assert.That(tracker.Build.Count, Is.EqualTo(1));
            Assert.That(ModifiersFrom(host.Health.Maximum, offering), Is.EqualTo(1));
            Assert.That(ModifiersFrom(host.Health.Maximum, meta), Is.EqualTo(1));
            Assert.That(host.Health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(host.Health.Maximum.Value, Is.EqualTo(130f).Within(0.001f));
            Assert.That(host.Health.Current.Value, Is.EqualTo(80f).Within(0.001f));
            host.Health.Dispose();
        }

        [Test]
        public void Add_UniqueHeal_SecondAddFails_RemoveKeepsTheHealAndAllowsAnotherOffer()
        {
            var offering = this.CreateMaxHealth("ZzSecondWind212", "Second Wind 212", 25f, true);
            var host = new Host(current: 40f, maximum: 100f);
            var bus = new SignalBus();
            using var tracker = this.Tracker(bus);

            Assert.That(BoonDebugGrant.Add(host, bus, offering.name), Is.EqualTo("Added 'ZzSecondWind212'."));
            Assert.That(host.Health.Maximum.Value, Is.EqualTo(125f).Within(0.001f));
            Assert.That(host.Health.Current.Value, Is.EqualTo(65f).Within(0.001f));
            Assert.That(host.Taken.Contains(offering), Is.True);

            var second = BoonDebugGrant.Add(host, bus, offering.name);
            Assert.That(second, Is.EqualTo("Boon 'ZzSecondWind212' is already taken."));
            Assert.That(host.Health.Current.Value, Is.EqualTo(65f).Within(0.001f));
            Assert.That(tracker.Build.Count, Is.EqualTo(1));

            Assert.That(
                BoonDebugGrant.Remove(host, tracker, offering.name, baselineMaxHp: 100f),
                Is.EqualTo("Removed 'ZzSecondWind212'."));
            Assert.That(tracker.Build.Count, Is.EqualTo(0));
            Assert.That(host.Health.Current.Value, Is.EqualTo(65f).Within(0.001f));
            Assert.That(host.Health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(host.Taken.Contains(offering), Is.False);
            Assert.That(offering.CanApply(host), Is.True);
            host.Health.Dispose();
        }

        [Test]
        public void Remove_StatUpgrade_LeavesARemainingUniqueHealMarked()
        {
            var heal = this.CreateMaxHealth("ZzMend212", "Mend 212", 25f, true);
            var stat = this.CreateStatUpgrade("ZzHaste212", 10f);
            var host = new Host(current: 40f, maximum: 100f);
            var bus = new SignalBus();
            using var tracker = this.Tracker(bus);

            BoonDebugGrant.Add(host, bus, heal.name);
            BoonDebugGrant.Add(host, bus, stat.name);

            Assert.That(
                BoonDebugGrant.Remove(host, tracker, stat.name, baselineMaxHp: 100f),
                Is.EqualTo("Removed 'ZzHaste212'."));
            Assert.That(tracker.Build.Count, Is.EqualTo(1));
            Assert.That(tracker.Build[0].Id, Is.EqualTo(heal.name));
            Assert.That(host.Health.Current.Value, Is.EqualTo(65f).Within(0.001f));
            Assert.That(host.Health.Maximum.Value, Is.EqualTo(125f).Within(0.001f));
            Assert.That(ModifiersFrom(host.Health.Maximum, stat), Is.EqualTo(0));
            Assert.That(host.Taken.Contains(heal), Is.True);
            Assert.That(heal.CanApply(host), Is.False);
            host.Health.Dispose();
        }

        [Test]
        public void Remove_MaxHealthOffering_RestoresBaselineAndKeepsTheHeal()
        {
            var offering = this.CreateMaxHealth("ZzIron212", "Iron 212", 40f, false);
            var host = new Host(current: 50f, maximum: 100f);
            var bus = new SignalBus();
            using var tracker = this.Tracker(bus);

            BoonDebugGrant.Add(host, bus, offering.name);
            Assert.That(host.Health.Maximum.Value, Is.EqualTo(140f).Within(0.001f));
            Assert.That(host.Health.Current.Value, Is.EqualTo(90f).Within(0.001f));

            BoonDebugGrant.Remove(host, tracker, offering.name, baselineMaxHp: 100f);

            Assert.That(host.Health.Maximum.Base, Is.EqualTo(100f).Within(0.001f));
            Assert.That(host.Health.Maximum.Value, Is.EqualTo(100f).Within(0.001f));
            Assert.That(host.Health.Current.Value, Is.EqualTo(90f).Within(0.001f));
            host.Health.Dispose();
        }

        [Test]
        public void Add_Relic_SecondAddFails_RemoveClearsOwnership()
        {
            var relic = this.CreateRelic("ZzRelic212", "Zz Relic 212");
            var host = new Host(current: 100f, maximum: 100f);
            host.With<IRelicInventory>(new RelicInventory());
            var bus = new SignalBus();
            using var tracker = this.Tracker(bus);

            Assert.That(BoonDebugGrant.Add(host, bus, "zzrelic212"), Is.EqualTo("Added 'ZzRelic212'."));
            Assert.That(host.Get<IRelicInventory>().Owns(relic), Is.True);
            Assert.That(tracker.Build.Count, Is.EqualTo(1));

            Assert.That(
                BoonDebugGrant.Add(host, bus, relic.name),
                Is.EqualTo("Relic 'ZzRelic212' is already owned."));
            Assert.That(tracker.Build.Count, Is.EqualTo(1));

            Assert.That(
                BoonDebugGrant.Remove(host, tracker, relic.name, baselineMaxHp: 100f),
                Is.EqualTo("Removed 'ZzRelic212'."));
            Assert.That(host.Get<IRelicInventory>().Owns(relic), Is.False);
            Assert.That(relic.CanApply(host), Is.True);
            Assert.That(tracker.Build.Count, Is.EqualTo(0));
            host.Health.Dispose();
        }

        [Test]
        public void Add_IneligibleEvolution_FailsWithoutEvolving()
        {
            var evolution = this.CreateEvolution("ZzEvoLocked212", "locked-relic");
            var weapon = new Weapon();
            var state = new EvolutionState();
            var host = new Host(current: 100f, maximum: 100f);
            host.With<IWeaponLoadout>(weapon);
            host.With<IEvolutionState>(state);
            host.With<IRelicInventory>(new RelicInventory());
            var bus = new SignalBus();
            using var tracker = this.Tracker(bus);

            var result = BoonDebugGrant.Add(host, bus, evolution.name);

            Assert.That(result, Is.EqualTo("Evolution 'ZzEvoLocked212' is not eligible."));
            Assert.That(weapon.IsEvolved, Is.False);
            Assert.That(state.Owns(evolution.Id), Is.False);
            Assert.That(tracker.Build.Count, Is.EqualTo(0));
            host.Health.Dispose();
        }

        [Test]
        public void Remove_Evolution_ClearsEvolvedState()
        {
            var evolution = this.CreateEvolution("ZzEvo212", null);
            var weapon = new Weapon();
            var state = new EvolutionState();
            var host = new Host(current: 100f, maximum: 100f);
            host.With<IWeaponLoadout>(weapon);
            host.With<IEvolutionState>(state);
            var bus = new SignalBus();
            using var tracker = this.Tracker(bus);

            Assert.That(BoonDebugGrant.Add(host, bus, evolution.name), Is.EqualTo("Added 'ZzEvo212'."));
            Assert.That(weapon.IsEvolved, Is.True);
            Assert.That(state.Owns(evolution.Id), Is.True);

            Assert.That(
                BoonDebugGrant.Remove(host, tracker, evolution.name, baselineMaxHp: 100f),
                Is.EqualTo("Removed 'ZzEvo212'."));
            Assert.That(weapon.IsEvolved, Is.False);
            Assert.That(state.Owns(evolution.Id), Is.False);
            Assert.That(evolution.CanApply(host), Is.True);
            host.Health.Dispose();
        }

        [Test]
        public void AddAndRemove_UnknownId_Fails()
        {
            var host = new Host(current: 100f, maximum: 100f);
            var bus = new SignalBus();
            using var tracker = this.Tracker(bus);

            Assert.That(BoonDebugGrant.Add(host, bus, "zzz-missing-offering-212"), Does.Contain("not found"));
            Assert.That(
                BoonDebugGrant.Remove(host, tracker, "zzz-missing-offering-212"),
                Does.Contain("not found"));
            host.Health.Dispose();
        }

        [Test]
        public void Remove_ReportsARemainingRowWhoseAssetIsMissing()
        {
            var offering = this.CreateStatUpgrade("ZzKeep212", 10f);
            var host = new Host(current: 100f, maximum: 100f);
            var bus = new SignalBus();
            using var tracker = this.Tracker(bus);
            BoonDebugGrant.Add(host, bus, offering.name);
            bus.Publish(new BoonGrantedSignal
            {
                Id = "ZzMissingRow212",
                DisplayName = "Missing Row",
                Source = RunChoiceSource.Offering,
            });

            var removed = BoonDebugGrant.Remove(host, tracker, offering.name, baselineMaxHp: 100f);

            Assert.That(removed, Is.EqualTo("Removed 'ZzKeep212'. Unresolved: ZzMissingRow212."));
            Assert.That(tracker.Build.Count, Is.EqualTo(1));
            Assert.That(tracker.Build[0].Id, Is.EqualTo("ZzMissingRow212"));
            Assert.That(ModifiersFrom(host.Health.Maximum, offering), Is.EqualTo(0));
            host.Health.Dispose();
        }

        [Test]
        public void Remove_WhenNotInTheBuild_Fails()
        {
            var offering = this.CreateMaxHealth("ZzIdle212", "Idle 212", 5f, false);
            var host = new Host(current: 100f, maximum: 100f);
            var bus = new SignalBus();
            using var tracker = this.Tracker(bus);

            Assert.That(
                BoonDebugGrant.Remove(host, tracker, offering.name),
                Is.EqualTo("Boon 'ZzIdle212' is not in the build."));
            Assert.That(host.Health.Current.Value, Is.EqualTo(100f).Within(0.001f));
            host.Health.Dispose();
        }

        private RunEndTracker Tracker(ISignalBus bus)
        {
            return new RunEndTracker(new IdleHealth(), null, bus, null, startTimeOverride: 0f);
        }

        private BoonTemplate CreateMaxHealth(string assetName, string displayName, float amount, bool isUnique)
        {
            _ = displayName;
            var modify = this.Track(ScriptableObject.CreateInstance<ModifyStatEffectTemplate>());
            SetField(modify, "statTarget", EffectStatTarget.MaximumHealth);
            SetField(modify, "mode", ModifierStackingMode.Additive);
            SetField(modify, "value", amount);
            var heal = this.Track(ScriptableObject.CreateInstance<HealEffectTemplate>());
            SetField(heal, "amount", amount);
            var offering = this.Track(ScriptableObject.CreateInstance<BoonTemplate>());
            offering.name = assetName;
            SetField(offering, "kind", BoonKind.MaxHealth);
            SetField(offering, "effects", new EffectTemplate[] { modify, heal });
            SetField(offering, "isUnique", isUnique);
            return offering;
        }

        private HealOffering CreateSustain(
            string assetName,
            string displayName,
            OfferingEffectType effectType,
            float amount,
            bool isUnique)
        {
            var offering = this.Track(ScriptableObject.CreateInstance<HealOffering>());
            offering.name = assetName;
            SetField(offering, "displayName", displayName);
            SetField(offering, "effectType", effectType);
            SetField(offering, "amount", amount);
            SetField(offering, "isUnique", isUnique);
            return offering;
        }

        private BoonTemplate CreateStatUpgrade(string assetName, float amount)
        {
            var effect = this.Track(ScriptableObject.CreateInstance<ModifyStatEffectTemplate>());
            SetField(effect, "statTarget", EffectStatTarget.MaximumHealth);
            SetField(effect, "mode", ModifierStackingMode.Additive);
            SetField(effect, "value", amount);
            var offering = this.Track(ScriptableObject.CreateInstance<BoonTemplate>());
            offering.name = assetName;
            SetField(offering, "kind", BoonKind.StatUpgrade);
            SetField(offering, "effects", new EffectTemplate[] { effect });
            return offering;
        }

        private RelicDefinition CreateRelic(string id, string displayName)
        {
            var relic = this.Track(ScriptableObject.CreateInstance<RelicDefinition>());
            relic.name = id;
            SetField(relic, "id", id);
            SetField(relic, "displayName", displayName);
            return relic;
        }

        private EvolutionDefinition CreateEvolution(string id, string requiredRelicId)
        {
            var evolution = this.Track(ScriptableObject.CreateInstance<EvolutionDefinition>());
            evolution.name = id;
            SetField(evolution, "id", id);
            SetField(evolution, "displayName", id);
            SetField(evolution, "requiredRelicId", requiredRelicId);
            return evolution;
        }

        private T Track<T>(T asset)
            where T : Object
        {
            this.created.Add(asset);
            return asset;
        }

        private static int ModifiersFrom(Stat stat, object source)
        {
            var count = 0;
            for (var i = 0; i < stat.Modifiers.Count; i++)
            {
                if (ReferenceEquals(stat.Modifiers[i].Source, source))
                {
                    count++;
                }
            }

            return count;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class IdleHealth : IHasHealth
        {
            public IHealth Health => null;
        }

        private sealed class Host : IRunHost, IHasHealth
        {
            private readonly Dictionary<System.Type, object> capabilities = new();

            public Host(float current, float maximum)
            {
                this.Health = new HealthState(this, null, maximum);
                this.Health.Current.Base = current;
                this.Taken = new TakenBoonSet();
                this.capabilities[typeof(IHasHealth)] = this;
                this.capabilities[typeof(ITakenBoons)] = this.Taken;
            }

            public HealthState Health { get; }

            public TakenBoonSet Taken { get; }

            IHealth IHasHealth.Health => this.Health;

            public Host With<T>(T capability)
                where T : class
            {
                this.capabilities[typeof(T)] = capability;
                return this;
            }

            public T Get<T>()
                where T : class
            {
                return (T)this.capabilities[typeof(T)];
            }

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

        private sealed class Weapon : IWeaponLoadout
        {
            public IStat Damage { get; } = new Stat { Base = 10f };

            public bool IsEvolved { get; private set; }

            public void AddDamageBonus(float amount)
            {
            }

            public void Evolve(float damageBonus)
            {
                this.IsEvolved = true;
            }

            public void ReduceRecoveryDuration(float amount)
            {
            }

            public void ReduceWindupDuration(float amount)
            {
            }

            public void AddActiveDuration(float amount)
            {
            }

            public void AddHitboxSize(float additive)
            {
            }

            public void AddForwardReach(float amount)
            {
            }

            public void AddRiposteMultiplier(float amount)
            {
            }

            public void Reset()
            {
                this.IsEvolved = false;
            }
        }
    }
}
