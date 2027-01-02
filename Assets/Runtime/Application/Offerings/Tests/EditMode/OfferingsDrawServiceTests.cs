using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingsDrawServiceTests
    {
        private static readonly BuildTag[] Health = { BuildTag.Health };
        private static readonly BuildTag[] Mana = { BuildTag.Mana };
        private readonly List<UnityEngine.Object> spawned = new();

        [TearDown]
        public void TearDown()
        {
            for (var i = this.spawned.Count - 1; i >= 0; i--)
            {
                if (this.spawned[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(this.spawned[i]);
                }
            }

            this.spawned.Clear();
        }

        [Test]
        public void Draw_HordeHand_FeaturesTheLeaningBoon_AndDropsTheOtherTag()
        {
            var mana = this.Boon("mana", BoonRarity.Rare, 4, BuildTag.Mana);
            var health = this.Boon("health", BoonRarity.Rare, 4, BuildTag.Health);
            var firstHeal = this.Heal("Mending");
            var secondHeal = this.Heal("Second Wind");
            var pool = this.PoolOf(mana, health, firstHeal, secondHeal);
            var host = new MemoryHost();
            host.Sympathy.Arm(Mana, Health);
            var service = new OfferingsDrawService();

            for (var seed = 0; seed < 12; seed++)
            {
                var result = service.Draw(new OfferingDrawRequest
                {
                    Pool = pool,
                    Host = host,
                    Encounter = OfferingEncounter.Horde,
                    Count = 3,
                    Random = new System.Random(seed),
                });

                Assert.That(Contains(result.Choices, mana), Is.True, "seed " + seed);
                Assert.That(Contains(result.Choices, health), Is.False, "seed " + seed);
            }
        }

        [Test]
        public void Draw_EliteHand_ForcesPassedEpic_AndReportsPityChanges()
        {
            var passed = this.Boon("passed-epic", BoonRarity.Epic, 1, BuildTag.Mana);
            var other = this.Boon("other-epic", BoonRarity.Epic, 1, BuildTag.Health);
            var firstHeal = this.Heal("Mending");
            var secondHeal = this.Heal("Vital Surge");
            var pool = this.PoolOf(other, passed, firstHeal, secondHeal);
            var host = new MemoryHost { Pity = new RecordingPity { ForcedEpicId = "passed-epic" } };
            var service = new OfferingsDrawService();

            var result = service.Draw(new OfferingDrawRequest
            {
                Pool = pool,
                Host = host,
                Encounter = OfferingEncounter.Elite,
                Count = 3,
                Random = new System.Random(2),
            });

            Assert.That(Contains(result.Choices, passed), Is.True);
            Assert.That(Contains(result.Choices, other), Is.False);
            Assert.That(result.PityChanges, Is.Not.Empty);
            Assert.That(host.Pity.AppliedChanges, Is.EqualTo(result.PityChanges.Count));
        }

        [Test]
        public void Draw_EliteHand_DealsAFirstRankUniqueUncommon()
        {
            var unique = this.Boon("unique-uncommon", BoonRarity.Uncommon, 1, BuildTag.Health);
            var pool = this.PoolOf(unique);
            var host = new MemoryHost();
            var service = new OfferingsDrawService();

            var result = service.Draw(new OfferingDrawRequest
            {
                Pool = pool,
                Host = host,
                Encounter = OfferingEncounter.Elite,
                Count = 3,
                Random = new System.Random(7),
            });

            Assert.That(Contains(result.Choices, unique), Is.True);
            Assert.That(OfferRankOf(result.Choices, unique), Is.EqualTo(1));
        }

        [Test]
        public void Draw_EliteHand_DealsALaterRankOfAStackableUncommon()
        {
            var stackable = this.Boon("stackable-uncommon", BoonRarity.Uncommon, 3, BuildTag.Health);
            var pool = this.PoolOf(stackable);
            var host = new MemoryHost { Stacks = new SingleStack(stackable) };
            var service = new OfferingsDrawService();

            var result = service.Draw(new OfferingDrawRequest
            {
                Pool = pool,
                Host = host,
                Encounter = OfferingEncounter.Elite,
                Count = 3,
                Random = new System.Random(8),
            });

            Assert.That(Contains(result.Choices, stackable), Is.True);
            Assert.That(OfferRankOf(result.Choices, stackable), Is.EqualTo(2));
        }

        [Test]
        public void Draw_EliteHand_OmitsAnUncommonAtRankCap()
        {
            var unique = this.Boon("capped-uncommon", BoonRarity.Uncommon, 1, BuildTag.Health);
            var pool = this.PoolOf(unique);
            var host = new MemoryHost();
            Assert.That(host.Inventory.TryAdd(unique), Is.True);
            var service = new OfferingsDrawService();

            var result = service.Draw(new OfferingDrawRequest
            {
                Pool = pool,
                Host = host,
                Encounter = OfferingEncounter.Elite,
                Count = 3,
                Random = new System.Random(9),
            });

            Assert.That(Contains(result.Choices, unique), Is.False);
        }

        [Test]
        public void Draw_EliteHand_AlwaysContainsARareOrBetterCard()
        {
            var uncommon = this.Boon("uncommon", BoonRarity.Uncommon, 1, BuildTag.Health);
            var rare = this.Boon("rare", BoonRarity.Rare, 1, BuildTag.Health);
            var firstHeal = this.Heal("Mending");
            var secondHeal = this.Heal("Second Wind");
            var pool = this.PoolOf(uncommon, rare, firstHeal, secondHeal);
            var host = new MemoryHost();
            var service = new OfferingsDrawService();

            var result = service.Draw(new OfferingDrawRequest
            {
                Pool = pool,
                Host = host,
                Encounter = OfferingEncounter.Elite,
                Count = 3,
                Random = new System.Random(14),
            });

            Assert.That(ContainsRareOrBetter(result.Choices), Is.True);
            Assert.That(Contains(result.Choices, rare), Is.True);
        }

        [Test]
        public void Draw_EliteHand_DealsFirstRankAegis()
        {
            var aegis = this.Boon("mana-barrier", BoonRarity.Rare, 4, BuildTag.Mana);
            var pool = this.PoolOf(aegis);
            var host = new MemoryHost();
            var service = new OfferingsDrawService();

            var result = service.Draw(new OfferingDrawRequest
            {
                Pool = pool,
                Host = host,
                Encounter = OfferingEncounter.Elite,
                Count = 3,
                Random = new System.Random(15),
            });

            Assert.That(Contains(result.Choices, aegis), Is.True);
            Assert.That(OfferRankOf(result.Choices, aegis), Is.EqualTo(1));
        }

        [Test]
        public void Draw_EliteHealFallback_DoesNotEraseTheLastRareOrBetterCard()
        {
            var uncommon = this.Boon("only-uncommon", BoonRarity.Uncommon, 1, BuildTag.Health);
            var rare = this.Boon("only-rare", BoonRarity.Rare, 4, BuildTag.Mana);
            var firstHeal = this.Heal("Mending");
            var secondHeal = this.Heal("Second Wind");
            var thirdHeal = this.Heal("Healing Draught");
            var pool = this.PoolOf(uncommon, rare, firstHeal, secondHeal, thirdHeal);
            var host = new MemoryHost();
            var service = new OfferingsDrawService();

            for (var seed = 0; seed < 16; seed++)
            {
                var result = service.Draw(new OfferingDrawRequest
                {
                    Pool = pool,
                    Host = host,
                    Encounter = OfferingEncounter.Elite,
                    Count = 3,
                    Random = new System.Random(seed),
                });

                Assert.That(ContainsRareOrBetter(result.Choices), Is.True, "seed " + seed);
            }
        }

        [Test]
        public void Draw_EliteHand_StampsTheNextRank()
        {
            var rare = this.Boon("rare", BoonRarity.Rare, 4, BuildTag.Health);
            var pool = this.PoolOf(rare);
            var host = new MemoryHost { Stacks = new SingleStack(rare) };
            var service = new OfferingsDrawService();

            var result = service.Draw(new OfferingDrawRequest
            {
                Pool = pool,
                Host = host,
                Encounter = OfferingEncounter.Elite,
                Count = 3,
                Random = new System.Random(4),
            });

            Assert.That(result.Choices.Count, Is.EqualTo(1));
            Assert.That(result.Choices[0].OfferRank, Is.EqualTo(2));
        }

        [Test]
        public void Draw_Reroll_ExcludesTheCurrentAndRejectedCards()
        {
            var first = this.Boon("first", BoonRarity.Common, 0, BuildTag.Health);
            var second = this.Boon("second", BoonRarity.Common, 0, BuildTag.Health);
            var third = this.Boon("third", BoonRarity.Common, 0, BuildTag.Health);
            var pool = this.PoolOf(first, second, third);
            var host = new MemoryHost();
            var service = new OfferingsDrawService();
            var exclude = new List<OfferingChoice>
            {
                OfferingChoice.FromBoon(first),
                OfferingChoice.FromBoon(second),
            };

            var result = service.Draw(new OfferingDrawRequest
            {
                Pool = pool,
                Host = host,
                Encounter = OfferingEncounter.Horde,
                Count = 1,
                Exclude = exclude,
                Random = new System.Random(5),
            });

            Assert.That(result.Choices.Count, Is.EqualTo(1));
            Assert.That(ReferenceEquals(result.Choices[0].Boon, third), Is.True);
        }

        [Test]
        public void RecordChoice_NotesTakenAndPassedEpics()
        {
            var passed = this.Boon("passed-epic", BoonRarity.Epic, 1, BuildTag.Mana);
            var taken = this.Boon("taken-epic", BoonRarity.Epic, 1, BuildTag.Health);
            var hand = new OfferingDrawResult(
                new[]
                {
                    OfferingChoice.FromBoon(passed, 1),
                    OfferingChoice.FromBoon(taken, 1),
                },
                Array.Empty<OfferingPityChange>());
            var host = new MemoryHost { Pity = new RecordingPity() };
            var service = new OfferingsDrawService();

            service.RecordChoice(hand, hand.Choices[1], host);

            Assert.That(host.Pity.Noted, Is.EqualTo(new[]
            {
                "passed-epic:passed",
                "taken-epic:taken",
            }));
        }

        private CompositeOfferingPool PoolOf(params ScriptableObject[] offerings)
        {
            var provider = ScriptableObject.CreateInstance<OfferingPool>();
            this.Track(provider);
            SetField(provider, "offerings", offerings);
            var pool = ScriptableObject.CreateInstance<CompositeOfferingPool>();
            this.Track(pool);
            SetField(pool, "providers", new ScriptableObject[] { provider });
            return pool;
        }

        private RelicDefinition Boon(string id, BoonRarity rarity, int rankCap, params BuildTag[] tags)
        {
            var boon = ScriptableObject.CreateInstance<RelicDefinition>();
            this.Track(boon);
            boon.name = id;
            SetField(boon, "id", id);
            SetField(boon, "displayName", id);
            SetField(boon, "rarity", rarity);
            SetField(boon, "maxStacks", rankCap);
            SetField(boon, "tags", tags ?? Array.Empty<BuildTag>());
            return boon;
        }

        private HealOffering Heal(string name)
        {
            var heal = ScriptableObject.CreateInstance<HealOffering>();
            this.Track(heal);
            heal.name = name;
            SetField(heal, "displayName", name);
            SetField(heal, "effectType", OfferingEffectType.Heal);
            SetField(heal, "amount", 10f);
            SetField(heal, "tags", Health);
            return heal;
        }

        private void Track(UnityEngine.Object asset)
        {
            this.spawned.Add(asset);
        }

        private static bool Contains(IReadOnlyList<OfferingChoice> choices, IBoon boon)
        {
            for (var i = 0; i < choices.Count; i++)
            {
                if (ReferenceEquals(choices[i].Boon, boon))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsRareOrBetter(IReadOnlyList<OfferingChoice> choices)
        {
            for (var i = 0; i < choices.Count; i++)
            {
                if (choices[i] != null && choices[i].IsBoon && choices[i].Boon.Rarity >= BoonRarity.Rare)
                {
                    return true;
                }
            }

            return false;
        }

        private static int OfferRankOf(IReadOnlyList<OfferingChoice> choices, IBoon boon)
        {
            for (var i = 0; i < choices.Count; i++)
            {
                if (ReferenceEquals(choices[i].Boon, boon))
                {
                    return choices[i].OfferRank;
                }
            }

            return 0;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, fieldName);
            field.SetValue(target, value);
        }

        private sealed class MemoryHost : IRunHost
        {
            public RelicInventory Inventory { get; } = new();

            public MemorySympathy Sympathy { get; } = new();

            public RecordingPity Pity { get; set; }

            public IBoonStacks Stacks { get; set; }

            private readonly FakeHealth health = new();

            public bool TryGet<T>(out T capability) where T : class
            {
                if (typeof(T) == typeof(IRelicInventory))
                {
                    capability = this.Inventory as T;
                    return capability != null;
                }

                if (typeof(T) == typeof(IDraftSympathy))
                {
                    capability = this.Sympathy as T;
                    return capability != null;
                }

                if (this.Pity != null && typeof(T) == typeof(IOfferingPity))
                {
                    capability = this.Pity as T;
                    return capability != null;
                }

                if (this.Stacks != null && typeof(T) == typeof(IBoonStacks))
                {
                    capability = this.Stacks as T;
                    return capability != null;
                }

                if (typeof(T) == typeof(IHasHealth))
                {
                    capability = this.health as T;
                    return capability != null;
                }

                capability = null;
                return false;
            }
        }

        private sealed class FakeHealth : IHasHealth
        {
            public IHealth Health => null;
        }

        private sealed class MemorySympathy : IDraftSympathy
        {
            private BuildTag[] leanToward = Array.Empty<BuildTag>();
            private BuildTag[] drop = Array.Empty<BuildTag>();

            public bool IsArmed => this.leanToward.Length > 0;

            public IReadOnlyList<BuildTag> LeanToward => this.leanToward;

            public IReadOnlyList<BuildTag> Drop => this.drop;

            public void Arm(IReadOnlyList<BuildTag> leanToward, IReadOnlyList<BuildTag> drop)
            {
                this.leanToward = copy(leanToward);
                this.drop = copy(drop);
            }

            public void Disarm()
            {
                this.leanToward = Array.Empty<BuildTag>();
                this.drop = Array.Empty<BuildTag>();
            }

            private static BuildTag[] copy(IReadOnlyList<BuildTag> source)
            {
                if (source == null || source.Count == 0)
                {
                    return Array.Empty<BuildTag>();
                }

                var result = new BuildTag[source.Count];
                for (var i = 0; i < source.Count; i++)
                {
                    result[i] = source[i];
                }

                return result;
            }
        }

        private sealed class SingleStack : IBoonStacks
        {
            private readonly IBoon boon;

            public SingleStack(IBoon boon)
            {
                this.boon = boon;
            }

            public int Count(IBoon boon)
            {
                return ReferenceEquals(boon, this.boon) ? 1 : 0;
            }

            public void Note(IBoon boon)
            {
            }

            public void Clear()
            {
            }
        }

        private sealed class RecordingPity : IOfferingPity
        {
            public string ForcedEpicId { get; set; }

            public int AppliedChanges { get; private set; }

            public readonly List<string> Noted = new();

            public bool HasOwed(OfferingEncounter encounter, OfferingSlot slot)
            {
                return false;
            }

            public void Owe(OfferingEncounter encounter, OfferingSlot slot)
            {
                this.AppliedChanges++;
            }

            public void ClearOwed(OfferingEncounter encounter, OfferingSlot slot)
            {
                this.AppliedChanges++;
            }

            public void NoteEpic(string boonId, bool taken)
            {
                this.Noted.Add(boonId + ":" + (taken ? "taken" : "passed"));
            }

            public bool TryForcedEpic(out string boonId)
            {
                boonId = this.ForcedEpicId;
                return !string.IsNullOrEmpty(boonId);
            }
        }
    }
}
