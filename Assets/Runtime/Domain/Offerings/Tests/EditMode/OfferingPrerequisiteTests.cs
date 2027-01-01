using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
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
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingPrerequisiteTests
    {
        [Test]
        public void EmptyList_StillOffers()
        {
            var offering = CreateSustain("Mending", isUnique: false);
            var host = new Host();

            Assert.IsTrue(OfferingPrerequisiteRules.Allows(null, null));
            Assert.IsTrue(OfferingPrerequisiteRules.Allows(System.Array.Empty<OfferingPrerequisite>(), host));
            Assert.IsTrue(offering.CanOffer(host));
        }

        [Test]
        public void NullHost_WithPrerequisite_CannotBeOffered()
        {
            var owns = Owns(CreateRelic("keen-blade"));
            var offering = CreateSustain("Gated", isUnique: false);
            SetField(offering, "prerequisites", new OfferingPrerequisite[] { null, owns });

            Assert.IsFalse(OfferingPrerequisiteRules.Allows(new OfferingPrerequisite[] { owns }, null));
            Assert.IsTrue(OfferingPrerequisiteRules.Allows(new OfferingPrerequisite[] { null }, null));
            Assert.IsFalse(offering.CanOffer(null));
        }

        [Test]
        public void OwnsRelic_HidesUntilAcquired_IncludingPoolDraw()
        {
            var relic = CreateRelic("keen-blade");
            var open = CreateSustain("Mending", isUnique: false);
            var gated = CreateSustain("Gated", isUnique: false);
            SetField(gated, "prerequisites", new[] { Owns(relic) });
            var inventory = new RelicInventory();
            var host = new Host().With<IRelicInventory>(inventory);
            var pool = CreatePool(open, gated);

            Assert.IsFalse(gated.CanOffer(host));
            var hidden = pool.Draw(2, host, new System.Random(1));
            Assert.AreEqual(1, hidden.Count);
            Assert.AreSame(open, hidden[0].Heal);

            inventory.TryAdd(relic);

            Assert.IsTrue(gated.CanOffer(host));
            var shown = pool.Draw(2, host, new System.Random(1));
            Assert.AreEqual(2, shown.Count);
        }

        [Test]
        public void OwnsEvolution_HidesUntilAcquired()
        {
            var evolution = ScriptableObject.CreateInstance<EvolutionDefinition>();
            evolution.name = "crimson-arc";
            SetField(evolution, "id", "crimson-arc");
            var gated = CreateSustain("Gated", isUnique: false);
            SetField(gated, "prerequisites", new[] { Owns(evolution) });
            var state = new EvolutionState();
            var host = new Host().With<IEvolutionState>(state);

            Assert.IsFalse(gated.CanOffer(host));

            Assert.IsTrue(state.TryAcquire(evolution.Id));
            Assert.IsTrue(gated.CanOffer(host));
        }

        [Test]
        public void OwnsUnique_HidesUntilTaken()
        {
            var unique = CreateSustain("Second Wind", isUnique: true);
            var gated = CreateSustain("Gated", isUnique: false);
            SetField(gated, "prerequisites", new[] { Owns(unique) });
            var taken = new TakenHealSet();
            var granted = 0;
            var bus = new SignalBus();
            bus.Subscribe<BoonGrantedSignal>(_ => granted++);
            var host = new Host(bus).With<ITakenHeals>(taken);

            Assert.IsFalse(gated.CanOffer(host));

            unique.Apply(host);

            Assert.AreEqual(0, granted);
            Assert.IsTrue(taken.Contains(unique));
            Assert.IsTrue(gated.CanOffer(host));
        }

        [Test]
        public void EquippedWeapon_HidesUntilThatWeaponIsEquipped()
        {
            var player = new GameObject(nameof(EquippedWeapon_HidesUntilThatWeaponIsEquipped));
            player.SetActive(false);
            var weapon = player.AddComponent<WeaponModule>();
            player.SetActive(true);
            var cleaverPrefab = BuildWeapon("Cleaver");
            var greatswordPrefab = BuildWeapon("Greatsword");
            var loosePrefab = BuildWeapon("Loose");
            var cleaver = CreateWeapon("cleaver", cleaverPrefab);
            var greatsword = CreateWeapon("greatsword", greatswordPrefab);
            var gated = ScriptableObject.CreateInstance<WeaponDamageBoon>();
            gated.name = "Riposte Honing";
            SetField(gated, "displayName", "Riposte Honing");
            SetField(gated, "prerequisites", new[] { RequiresWeapon(cleaver) });
            var host = new Host()
                .With<IWeaponLoadout>(weapon)
                .With<IEquippedWeapon>(weapon);

            Assert.IsFalse(gated.CanApply(host));

            weapon.Equip(greatsword);
            Assert.AreEqual("greatsword", weapon.Id);
            Assert.IsFalse(gated.CanApply(host));

            weapon.Equip(cleaver);
            Assert.AreEqual("cleaver", weapon.Id);
            Assert.IsTrue(gated.CanApply(host));

            weapon.Equip(loosePrefab);
            Assert.AreEqual(string.Empty, weapon.Id);
            Assert.IsFalse(gated.CanApply(host));

            Object.DestroyImmediate(player);
            Object.DestroyImmediate(cleaverPrefab);
            Object.DestroyImmediate(greatswordPrefab);
            Object.DestroyImmediate(loosePrefab);
        }

        [Test]
        public void EquippedAbility_HidesUntilThatAbilityIsEquipped()
        {
            var gated = ScriptableObject.CreateInstance<RelicDefinition>();
            gated.name = "Umbral Cut";
            SetField(gated, "displayName", "Umbral Cut");
            SetField(gated, "prerequisites", new OfferingPrerequisite[] { RequiresAbility(SignatureAbilityIds.Shadowstep) });
            var inventory = new RelicInventory();
            var equipped = new NamedAbility(SignatureAbilityIds.Skyfall);
            var host = new Host()
                .With<IRelicInventory>(inventory)
                .With<IHasEquippedAbility>(equipped);

            Assert.IsFalse(gated.CanApply(host));

            equipped.EquippedAbilityId = SignatureAbilityIds.Shadowstep;
            Assert.IsTrue(gated.CanApply(host));
        }

        [Test]
        public void CombinedPrerequisites_RequireEveryCheck()
        {
            var relic = CreateRelic("keen-blade");
            var weaponId = new NamedWeapon(string.Empty);
            var gated = CreateSustain("Gated", isUnique: false);
            SetField(
                gated,
                "prerequisites",
                new OfferingPrerequisite[] { Owns(relic), RequiresWeapon(CreateWeapon("cleaver", null)) });
            var inventory = new RelicInventory();
            var host = new Host()
                .With<IRelicInventory>(inventory)
                .With<IEquippedWeapon>(weaponId);

            Assert.IsFalse(gated.CanOffer(host));

            inventory.TryAdd(relic);
            Assert.IsFalse(gated.CanOffer(host));

            weaponId.Id = "greatsword";
            Assert.IsFalse(gated.CanOffer(host));

            weaponId.Id = "cleaver";
            Assert.IsTrue(gated.CanOffer(host));
        }

        [Test]
        public void Evolution_ExtraPrerequisite_StaysHiddenUntilMet()
        {
            var evolution = ScriptableObject.CreateInstance<EvolutionDefinition>();
            evolution.name = "crimson-arc";
            SetField(evolution, "id", "crimson-arc");
            SetField(evolution, "target", EvolutionTarget.Weapon);
            SetField(evolution, "requiredRelicId", "keen-blade");
            SetField(evolution, "prerequisites", new[] { RequiresWeapon(CreateWeapon("cleaver", null)) });
            var inventory = new RelicInventory();
            inventory.TryAdd(CreateRelic("keen-blade"));
            var equipped = new NamedWeapon(string.Empty);
            var host = new Host()
                .With<IRelicInventory>(inventory)
                .With<IEvolutionState>(new EvolutionState())
                .With<IWeaponLoadout>(new IdleWeapon())
                .With<IEquippedWeapon>(equipped);

            Assert.IsFalse(evolution.CanApply(host));

            equipped.Id = "cleaver";
            Assert.IsTrue(evolution.CanApply(host));
        }

        private static CompositeOfferingPool CreatePool(params HealOffering[] offerings)
        {
            var provider = ScriptableObject.CreateInstance<OfferingPool>();
            SetField(provider, "offerings", offerings);
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(pool, "providers", new ScriptableObject[] { provider });
            return pool;
        }

        private static HealOffering CreateSustain(string name, bool isUnique)
        {
            var offering = ScriptableObject.CreateInstance<HealOffering>();
            offering.name = name;
            SetField(offering, "displayName", name);
            SetField(offering, "effectType", OfferingEffectType.Heal);
            SetField(offering, "amount", 10f);
            SetField(offering, "isUnique", isUnique);
            return offering;
        }

        private static RelicDefinition CreateRelic(string id)
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = id;
            SetField(relic, "id", id);
            SetField(relic, "displayName", id);
            return relic;
        }

        private static StartingWeaponDefinition CreateWeapon(string id, GameObject prefab)
        {
            var weapon = ScriptableObject.CreateInstance<StartingWeaponDefinition>();
            weapon.name = id;
            SetField(weapon, "id", id);
            SetField(weapon, "prefab", prefab);
            return weapon;
        }

        private static OwnsPrerequisite Owns(ScriptableObject required)
        {
            var prerequisite = ScriptableObject.CreateInstance<OwnsPrerequisite>();
            SetField(prerequisite, "required", required);
            return prerequisite;
        }

        private static EquippedWeaponPrerequisite RequiresWeapon(StartingWeaponDefinition weapon)
        {
            var prerequisite = ScriptableObject.CreateInstance<EquippedWeaponPrerequisite>();
            SetField(prerequisite, "weapon", weapon);
            return prerequisite;
        }

        private static EquippedAbilityPrerequisite RequiresAbility(string abilityId)
        {
            var prerequisite = ScriptableObject.CreateInstance<EquippedAbilityPrerequisite>();
            SetField(prerequisite, "abilityId", abilityId);
            return prerequisite;
        }

        private static GameObject BuildWeapon(string name)
        {
            var root = new GameObject(name);
            WeaponCast.ApplyProfile(root, WeaponProfile.Shortsword);
            return root;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class Host : IRunHost, IHasHealth
        {
            private readonly Dictionary<System.Type, object> map = new();

            public Host(ISignalBus signalBus = null)
            {
                this.Health = new Health(this, signalBus, 100f);
                this.map[typeof(IHasHealth)] = this;
            }

            public Health Health { get; }

            IHealth IHasHealth.Health => this.Health;

            public Host With<T>(T capability) where T : class
            {
                if (capability != null)
                {
                    this.map[typeof(T)] = capability;
                }

                return this;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.map.TryGetValue(typeof(T), out var value) && value is T typed)
                {
                    capability = typed;
                    return true;
                }

                capability = null;
                return false;
            }
        }

        private sealed class NamedWeapon : IEquippedWeapon
        {
            public NamedWeapon(string id)
            {
                this.Id = id;
            }

            public string Id { get; set; }

            public bool UsesBow => this.Id == "bow";
        }

        private sealed class NamedAbility : IHasEquippedAbility
        {
            public NamedAbility(string id)
            {
                this.EquippedAbilityId = id;
            }

            public string EquippedAbilityId { get; set; }
        }

        private sealed class IdleWeapon : IWeaponLoadout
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
