using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Evolutions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Rewards;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Content.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings;
using TravisRFrench.Signals;
using UnityEditor;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class DraftLeanTests
    {
        private static readonly BuildTag[] Health = { BuildTag.Health };
        private static readonly BuildTag[] Mana = { BuildTag.Mana };

        [Test]
        public void TryDraw_IncludesHealth_IncludesANonHealthCard_AndDropsMana()
        {
            var ironHeart = Relic("iron-heart", BuildTag.Health);
            var heal = Heal("Mending");
            var wildA = Relic("keen-blade");
            var wildB = Relic("glass-fang");
            var mana = Relic("mana-barrier", BuildTag.Mana);
            var candidates = Cards(ironHeart, heal, wildA, wildB, mana);

            try
            {
                for (var seed = 0; seed < 24; seed++)
                {
                    Assert.IsTrue(DraftLean.TryDraw(candidates, Health, Mana, 3, new System.Random(seed), out var drawn));
                    Assert.AreEqual(3, drawn.Count);
                    Assert.IsTrue(HasTag(drawn, BuildTag.Health));
                    Assert.IsTrue(HasCardWithout(drawn, BuildTag.Health));
                    Assert.IsFalse(Contains(drawn, mana));
                }
            }
            finally
            {
                Destroy(ironHeart, heal, wildA, wildB, mana);
            }
        }

        [Test]
        public void TryDraw_CanOfferIronHeartWithNoHeal()
        {
            var ironHeart = Relic("iron-heart", BuildTag.Health);
            var heal = Heal("Mending");
            var wildA = Relic("keen-blade");
            var wildB = Relic("glass-fang");
            var candidates = Cards(ironHeart, heal, wildA, wildB);

            try
            {
                var found = false;
                for (var seed = 0; seed < 48; seed++)
                {
                    Assert.IsTrue(DraftLean.TryDraw(candidates, Health, Mana, 3, new System.Random(seed), out var drawn));
                    if (Contains(drawn, ironHeart) && !Contains(drawn, heal))
                    {
                        found = true;
                        break;
                    }
                }

                Assert.IsTrue(found);
            }
            finally
            {
                Destroy(ironHeart, heal, wildA, wildB);
            }
        }

        [Test]
        public void TryDraw_UntaggedMaxHealthRelic_DoesNotFillTheSupportSlot()
        {
            var bloodOak = Relic("blood-oak");
            var wild = Relic("keen-blade");
            var mana = Relic("mana-barrier", BuildTag.Mana);
            var candidates = Cards(bloodOak, wild, mana);

            try
            {
                Assert.IsFalse(DraftLean.TryDraw(candidates, Health, Mana, 3, new System.Random(1), out _));
            }
            finally
            {
                Destroy(bloodOak, wild, mana);
            }
        }

        [Test]
        public void TryDraw_SameSeed_IsDeterministic()
        {
            var ironHeart = Relic("iron-heart", BuildTag.Health);
            var heal = Heal("Mending");
            var wildA = Relic("keen-blade");
            var wildB = Relic("glass-fang");
            var candidates = Cards(ironHeart, heal, wildA, wildB);

            try
            {
                Assert.IsTrue(DraftLean.TryDraw(candidates, Health, Mana, 3, new System.Random(7), out var first));
                Assert.IsTrue(DraftLean.TryDraw(candidates, Health, Mana, 3, new System.Random(7), out var second));
                Assert.AreEqual(first.Count, second.Count);
                for (var i = 0; i < first.Count; i++)
                {
                    Assert.AreSame(first[i], second[i]);
                }
            }
            finally
            {
                Destroy(ironHeart, heal, wildA, wildB);
            }
        }

        [Test]
        public void CollectCandidates_HidesEvolutionUntilItsRelicIsOwned_AndLeanCanOfferIt()
        {
            var ironHeart = Relic("iron-heart", BuildTag.Health);
            var heal = Heal("Mending");
            var wild = Relic("glass-fang");
            var mana = Relic("mana-barrier", BuildTag.Mana);
            var evolution = ScriptableObject.CreateInstance<EvolutionDefinition>();
            evolution.name = "crimson-arc";
            SetField(evolution, "id", "crimson-arc");
            SetField(evolution, "displayName", "Crimson Arc");
            SetField(evolution, "requiredRelicId", "keen-blade");
            SetField(evolution, "target", EvolutionTarget.Weapon);

            var relicProvider = ScriptableObject.CreateInstance<StaticBoonProvider>();
            SetField(relicProvider, "kind", BoonKind.Relic);
            SetField(relicProvider, "offerings", new ScriptableObject[] { ironHeart, wild, mana });
            var sustain = ScriptableObject.CreateInstance<OfferingPool>();
            SetField(sustain, "offerings", new ScriptableObject[] { heal });
            var evolutions = ScriptableObject.CreateInstance<EvolveBoonProvider>();
            SetField(evolutions, "evolutions", new[] { evolution });
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(pool, "providers", new ScriptableObject[] { relicProvider, sustain, evolutions });

            var host = new MemoryHost(withWeapon: true);

            try
            {
                var before = pool.CollectCandidates(host);
                Assert.IsFalse(Contains(before, evolution));

                host.Inventory.TryAdd(Relic("keen-blade"));
                var after = pool.CollectCandidates(host);
                Assert.IsTrue(Contains(after, evolution));

                var offered = false;
                for (var seed = 0; seed < 48; seed++)
                {
                    Assert.IsTrue(DraftLean.TryDraw(after, Health, Mana, 3, new System.Random(seed), out var drawn));
                    Assert.IsFalse(Contains(drawn, mana));
                    if (Contains(drawn, evolution))
                    {
                        offered = true;
                    }
                }

                Assert.IsTrue(offered);
            }
            finally
            {
                Destroy(ironHeart, heal, wild, mana, evolution, relicProvider, sustain, evolutions, pool);
            }
        }

        [Test]
        public void AcquiringBloodPrice_ArmsHealthLeanAndManaDrop_EmptyDirectionDoesNot()
        {
            var bloodPrice = Relic("blood-price");
            SetField(bloodPrice, "leanToward", Health);
            SetField(bloodPrice, "drop", Mana);
            var plain = Relic("keen-blade");
            var armed = new MemoryHost();
            var idle = new MemoryHost();

            try
            {
                bloodPrice.Apply(armed);
                Assert.IsTrue(armed.Sympathy.IsArmed);
                Assert.That(armed.Sympathy.LeanToward, Is.EqualTo(Health));
                Assert.That(armed.Sympathy.Drop, Is.EqualTo(Mana));

                plain.Apply(armed);
                Assert.That(armed.Sympathy.LeanToward, Is.EqualTo(Health));

                plain.Apply(idle);
                Assert.IsFalse(idle.Sympathy.IsArmed);
            }
            finally
            {
                Destroy(bloodPrice, plain);
            }
        }

        [Test]
        public void OpenChoices_WithoutSupport_LeavesTheLeanArmed()
        {
            var wildA = Relic("keen-blade");
            var wildB = Relic("glass-fang");
            var mana = Relic("mana-barrier", BuildTag.Mana);
            var pool = PoolOf(out var provider, wildA, wildB, mana);
            var host = new MemoryHost();
            host.Sympathy.Arm(Health, Mana);
            var presenter = new OfferingMenuPresenter(new FakeView(), new SignalBus(), pool, host, new System.Random(3), rewards: CreateRewards());

            try
            {
                presenter.Initialize();
                presenter.OpenChoices();
                Assert.IsTrue(presenter.IsOpen);
                Assert.IsTrue(host.Sympathy.IsArmed);
            }
            finally
            {
                presenter.Dispose();
                Destroy(wildA, wildB, mana, provider, pool);
            }
        }

        [Test]
        public void OpenChoices_KeepsTheLean_AndFeaturesSupportOverTheDrop()
        {
            var ironHeart = Relic("iron-heart", BuildTag.Health);
            var heal = Heal("Mending");
            var wildA = Relic("keen-blade");
            var wildB = Relic("glass-fang");
            var mana = Relic("mana-barrier", BuildTag.Mana);
            var pool = PoolOf(out var provider, ironHeart, heal, wildA, wildB, mana);
            var sawMana = false;

            try
            {
                for (var seed = 0; seed < 20; seed++)
                {
                    var host = new MemoryHost();
                    host.Sympathy.Arm(Health, Mana);
                    var presenter = new OfferingMenuPresenter(new FakeView(), new SignalBus(), pool, host, new System.Random(seed), rewards: CreateRewards());
                    presenter.Initialize();
                    presenter.OpenChoices();

                    var first = presenter.DescribeChoices();
                    Assert.That(first, Does.Contain("iron-heart"));
                    Assert.That(first, Does.Not.Contain("mana-barrier"));
                    Assert.IsTrue(host.Sympathy.IsArmed);
                    presenter.Dispose();
                }

                for (var seed = 0; seed < 40; seed++)
                {
                    var host = new MemoryHost();
                    host.Inventory.TryAdd(ironHeart);
                    host.Sympathy.Arm(Health, Mana);
                    var presenter = new OfferingMenuPresenter(new FakeView(), new SignalBus(), pool, host, new System.Random(seed), rewards: CreateRewards());
                    presenter.Initialize();
                    presenter.OpenChoices();
                    if (presenter.DescribeChoices().Contains("mana-barrier"))
                    {
                        sawMana = true;
                    }

                    Assert.IsTrue(host.Sympathy.IsArmed);
                    presenter.Dispose();
                }

                Assert.IsTrue(sawMana);
            }
            finally
            {
                Destroy(ironHeart, heal, wildA, wildB, mana, provider, pool);
            }
        }

        [Test]
        public void ClearBoonBuild_DisarmsThePendingDirection()
        {
            var go = new GameObject(nameof(DraftLeanTests));
            var host = go.AddComponent<RunHostBehaviour>();
            var sympathy = go.AddComponent<DraftSympathyBehaviour>();
            sympathy.Arm(Health, Mana);

            try
            {
                Assert.IsTrue(sympathy.IsArmed);
                BoonBuild.Clear(BoonBuildParts.FromPlayer(go));
                Assert.IsFalse(sympathy.IsArmed);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ShopStock_WhileADirectionIsArmed_CanStillOfferMana()
        {
            var mana = Relic("mana-barrier", BuildTag.Mana);
            var wildA = Relic("keen-blade");
            var wildB = Relic("glass-fang");
            var heal = Heal("Mending");
            var provider = ScriptableObject.CreateInstance<OfferingPool>();
            SetField(provider, "offerings", new ScriptableObject[] { mana, wildA, wildB, heal });
            var source = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(source, "providers", new ScriptableObject[] { provider });
            var prices = ScriptableObject.CreateInstance<ShopPriceTable>();
            SetField(prices, "defaultPrice", 30);
            var shop = ScriptableObject.CreateInstance<ShopStockPool>();
            SetField(shop, "sourcePool", source);
            SetField(shop, "priceTable", prices);
            SetField(shop, "stockCount", 4);
            var host = new MemoryHost();
            host.Sympathy.Arm(Health, Mana);

            try
            {
                var stock = shop.Draw(host, new System.Random(1));
                Assert.AreEqual(4, stock.Count);
                var found = false;
                for (var i = 0; i < stock.Count; i++)
                {
                    if (ReferenceEquals(stock[i].Choice?.Asset, mana))
                    {
                        found = true;
                    }
                }

                Assert.IsTrue(found);
                Assert.IsTrue(host.Sympathy.IsArmed);
            }
            finally
            {
                Destroy(mana, wildA, wildB, heal, provider, source, prices, shop);
            }
        }

        [Test]
        public void Catalog_TagsTheNamedBloodPriceCards_AndTagsBloodOakHealth()
        {
            var bloodPrice = Load<RelicDefinition>("Assets/Runtime/Content/Boons/Relics/Blood Price.asset");
            var ironHeart = Load<RelicDefinition>("Assets/Runtime/Content/Boons/Relics/Iron Heart.asset");
            var manaBarrier = Load<RelicDefinition>("Assets/Runtime/Content/Boons/Relics/Mana Barrier.asset");
            var bloodOak = Load<RelicDefinition>("Assets/Runtime/Content/Boons/Relics/Blood Oak.asset");
            var mending = Load<HealOffering>("Assets/Runtime/Content/Offerings/Mending.asset");
            var secondWind = Load<HealOffering>("Assets/Runtime/Content/Offerings/Second Wind.asset");
            var vitalSurge = Load<HealOffering>("Assets/Runtime/Content/Offerings/Vital Surge.asset");
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Players/PlayerCharacter.prefab");

            Assert.That(bloodPrice.LeanToward, Is.EqualTo(Health));
            Assert.That(bloodPrice.Drop, Is.EqualTo(Mana));
            Assert.That(ironHeart.Tags, Is.EqualTo(Health));
            Assert.That(mending.Tags, Is.EqualTo(Health));
            Assert.That(secondWind.Tags, Is.EqualTo(Health));
            Assert.That(vitalSurge.Tags, Is.EqualTo(Health));
            Assert.That(manaBarrier.Tags, Is.EqualTo(Mana));
            Assert.That(bloodOak.Tags, Is.EqualTo(Health));
            Assert.That(player.GetComponent<DraftSympathyBehaviour>(), Is.Not.Null);
        }

        private static RewardService CreateRewards()
        {
            return ScriptableObject.CreateInstance<RewardService>();
        }

        private static CompositeOfferingPool PoolOf(out OfferingPool provider, params ScriptableObject[] offerings)
        {
            provider = ScriptableObject.CreateInstance<OfferingPool>();
            SetField(provider, "offerings", offerings);
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            SetField(pool, "providers", new ScriptableObject[] { provider });
            return pool;
        }

        private static RelicDefinition Relic(string id, params BuildTag[] tags)
        {
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = id;
            SetField(relic, "id", id);
            SetField(relic, "displayName", id);
            SetField(relic, "tags", tags ?? System.Array.Empty<BuildTag>());
            return relic;
        }

        private static HealOffering Heal(string name)
        {
            var offering = ScriptableObject.CreateInstance<HealOffering>();
            offering.name = name;
            SetField(offering, "displayName", name);
            SetField(offering, "effectType", OfferingEffectType.Heal);
            SetField(offering, "amount", 10f);
            SetField(offering, "tags", Health);
            return offering;
        }

        private static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            Assert.That(asset, Is.Not.Null, path);
            return asset;
        }

        private static OfferingChoice[] Cards(params ScriptableObject[] assets)
        {
            var choices = new OfferingChoice[assets.Length];
            for (var i = 0; i < assets.Length; i++)
            {
                choices[i] = assets[i] switch
                {
                    HealOffering heal => OfferingChoice.FromHeal(heal),
                    IBoon boon => OfferingChoice.FromBoon(boon),
                    _ => null,
                };
            }

            return choices;
        }

        private static bool HasTag(IReadOnlyList<OfferingChoice> drawn, BuildTag tag)
        {
            for (var i = 0; i < drawn.Count; i++)
            {
                if (Has(drawn[i], tag))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasCardWithout(IReadOnlyList<OfferingChoice> drawn, BuildTag tag)
        {
            for (var i = 0; i < drawn.Count; i++)
            {
                if (!Has(drawn[i], tag))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Has(OfferingChoice offering, BuildTag tag)
        {
            var tags = offering.Tags;
            if (tags == null)
            {
                return false;
            }

            for (var i = 0; i < tags.Count; i++)
            {
                if (tags[i] == tag)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Contains(IReadOnlyList<OfferingChoice> drawn, Object asset)
        {
            for (var i = 0; i < drawn.Count; i++)
            {
                if (drawn[i] != null && ReferenceEquals(drawn[i].Asset, asset))
                {
                    return true;
                }
            }

            return false;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private static void Destroy(params Object[] objects)
        {
            for (var i = 0; i < objects.Length; i++)
            {
                if (objects[i] != null)
                {
                    Object.DestroyImmediate(objects[i]);
                }
            }
        }

        private sealed class MemoryHost : IRunHost
        {
            public MemoryHost(bool withWeapon = false)
            {
                if (withWeapon)
                {
                    this.Weapon = new FakeWeapon();
                    this.Evolutions = new EvolutionState();
                }
            }

            public RelicInventory Inventory { get; } = new RelicInventory();

            public MemorySympathy Sympathy { get; } = new MemorySympathy();

            public IWeaponLoadout Weapon { get; }

            public IEvolutionState Evolutions { get; }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (typeof(T) == typeof(IRelicInventory))
                {
                    capability = this.Inventory as T;
                    return true;
                }

                if (typeof(T) == typeof(IDraftSympathy))
                {
                    capability = this.Sympathy as T;
                    return true;
                }

                if (typeof(T) == typeof(IHasHealth))
                {
                    capability = new FakeHealth() as T;
                    return capability != null;
                }

                if (this.Weapon != null && typeof(T) == typeof(IWeaponLoadout))
                {
                    capability = this.Weapon as T;
                    return true;
                }

                if (this.Evolutions != null && typeof(T) == typeof(IEvolutionState))
                {
                    capability = this.Evolutions as T;
                    return true;
                }

                capability = null;
                return false;
            }
        }

        private sealed class MemorySympathy : IDraftSympathy
        {
            private BuildTag[] leanToward = System.Array.Empty<BuildTag>();
            private BuildTag[] drop = System.Array.Empty<BuildTag>();

            public bool IsArmed => this.leanToward.Length > 0;

            public IReadOnlyList<BuildTag> LeanToward => this.leanToward;

            public IReadOnlyList<BuildTag> Drop => this.drop;

            public void Arm(IReadOnlyList<BuildTag> leanToward, IReadOnlyList<BuildTag> drop)
            {
                this.leanToward = Copy(leanToward);
                this.drop = Copy(drop);
            }

            public void Disarm()
            {
                this.leanToward = System.Array.Empty<BuildTag>();
                this.drop = System.Array.Empty<BuildTag>();
            }

            private static BuildTag[] Copy(IReadOnlyList<BuildTag> source)
            {
                if (source == null || source.Count == 0)
                {
                    return System.Array.Empty<BuildTag>();
                }

                var copy = new BuildTag[source.Count];
                for (var i = 0; i < source.Count; i++)
                {
                    copy[i] = source[i];
                }

                return copy;
            }
        }

        private sealed class FakeHealth : IHasHealth
        {
            public IHealth Health => null;
        }

        private sealed class FakeWeapon : IWeaponLoadout
        {
            public IStat Damage => null;

            public bool IsEvolved => false;

            public void AddDamageBonus(float amount)
            {
            }

            public void Evolve(float damageBonus)
            {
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
            }
        }

        private sealed class FakeView : IOfferingMenuView
        {
            public event System.Action<int> OfferingChosen;

            public event System.Action<int> RerollChosen;

            public bool IsVisible { get; private set; }

            public void Show(IReadOnlyList<OfferingPresentation> offerings)
            {
                this.IsVisible = true;
            }

            public void SetRerollAvailable(IReadOnlyList<bool> available)
            {
            }

            public void ReplaceCard(int index, OfferingPresentation presentation, bool rerollAvailable)
            {
            }

            public void Hide()
            {
                this.IsVisible = false;
            }
        }
    }
}
