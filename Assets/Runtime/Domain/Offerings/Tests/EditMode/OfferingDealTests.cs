using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Offerings
{
    public class OfferingDealTests
    {
        [Test]
        public void HordeRecipe_DealsTwoCommonsAndAFeaturedCard()
        {
            var slots = OfferingRecipes.For(OfferingEncounter.Horde);
            Assert.That(slots, Is.EqualTo(new[]
            {
                OfferingSlot.Common,
                OfferingSlot.Common,
                OfferingSlot.Featured,
            }));

            var firstCommon = new RankedBoon("common-a", BoonRarity.Common, 0, BuildTag.Health);
            var secondCommon = new RankedBoon("common-b", BoonRarity.Common, 0, BuildTag.Mana);
            var featured = new RankedBoon("featured", BoonRarity.Uncommon, 1, BuildTag.Health);
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice>
                {
                    OfferingChoice.FromBoon(firstCommon, 1),
                    OfferingChoice.FromBoon(secondCommon, 1),
                    OfferingChoice.FromBoon(featured, 1),
                },
                OfferingEncounter.Horde,
                null,
                null,
                3,
                new System.Random(4)).Choices;

            Assert.That(dealt, Has.Count.EqualTo(3));
            Assert.That(Contains(dealt, firstCommon), Is.True);
            Assert.That(Contains(dealt, secondCommon), Is.True);
            Assert.That(Contains(dealt, featured), Is.True);
        }

        [Test]
        public void FeaturedSlot_SkipsANumberOnlyBump()
        {
            var bump = new RankedBoon("bump", BoonRarity.Rare, 4, false, BuildTag.Weapon);
            var fightRule = new RankedBoon("fight-rule", BoonRarity.Rare, 4, BuildTag.Weapon);
            var firstHeal = Heal("Mending");
            var secondHeal = Heal("Second Wind");
            var candidates = new List<OfferingChoice>
            {
                OfferingChoice.FromBoon(bump, 1),
                OfferingChoice.FromBoon(fightRule, 1),
                OfferingChoice.FromHeal(firstHeal),
                OfferingChoice.FromHeal(secondHeal),
            };

            for (var seed = 0; seed < 12; seed++)
            {
                var dealt = OfferingDeal.Draw(
                    candidates,
                    OfferingEncounter.Horde,
                    null,
                    null,
                    3,
                    new System.Random(seed)).Choices;
                Assert.That(Contains(dealt, fightRule), Is.True, "seed " + seed);
                Assert.That(Contains(dealt, bump), Is.False, "seed " + seed);
            }

            Object.DestroyImmediate(firstHeal);
            Object.DestroyImmediate(secondHeal);
        }

        [Test]
        public void EliteFeatured_SkipsANumberOnlyBump()
        {
            var bump = new RankedBoon("elite-bump", BoonRarity.Epic, 1, false, BuildTag.Ability);
            var fightRule = new RankedBoon("elite-fight-rule", BoonRarity.Epic, 1, BuildTag.Ability);
            var firstHeal = Heal("Mending");
            var secondHeal = Heal("Second Wind");
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice>
                {
                    OfferingChoice.FromBoon(bump, 1),
                    OfferingChoice.FromBoon(fightRule, 1),
                    OfferingChoice.FromHeal(firstHeal),
                    OfferingChoice.FromHeal(secondHeal),
                },
                OfferingEncounter.Elite,
                null,
                null,
                3,
                new System.Random(3)).Choices;

            Assert.That(Contains(dealt, fightRule), Is.True);
            Assert.That(Contains(dealt, bump), Is.False);
            Object.DestroyImmediate(firstHeal);
            Object.DestroyImmediate(secondHeal);
        }

        [Test]
        public void EliteFeatured_CanDealARareFightRuleBoon()
        {
            var fightRule = new RankedBoon("elite-rare-fight-rule", BoonRarity.Rare, 1, BuildTag.Skyfall);
            var firstHeal = Heal("Mending");
            var secondHeal = Heal("Second Wind");
            var thirdHeal = Heal("Healing Draught");
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice>
                {
                    OfferingChoice.FromBoon(fightRule, 1),
                    OfferingChoice.FromHeal(firstHeal),
                    OfferingChoice.FromHeal(secondHeal),
                    OfferingChoice.FromHeal(thirdHeal),
                },
                OfferingEncounter.Elite,
                null,
                null,
                3,
                new System.Random(5)).Choices;

            Assert.That(Contains(dealt, fightRule), Is.True);
            Object.DestroyImmediate(firstHeal);
            Object.DestroyImmediate(secondHeal);
            Object.DestroyImmediate(thirdHeal);
        }

        [Test]
        public void EliteHand_KeepsRareOrBetter_WhenTheOnlyRareIsANumberOnlyBump()
        {
            var uncommon = new RankedBoon("elite-uncommon", BoonRarity.Uncommon, 1, BuildTag.Health);
            var bump = new RankedBoon("elite-rare-bump", BoonRarity.Rare, 1, false, BuildTag.Weapon);
            var heal = Heal("Mending");
            var otherHeal = Heal("Second Wind");
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice>
                {
                    OfferingChoice.FromBoon(uncommon, 1),
                    OfferingChoice.FromBoon(bump, 1),
                    OfferingChoice.FromHeal(heal),
                    OfferingChoice.FromHeal(otherHeal),
                },
                OfferingEncounter.Elite,
                null,
                null,
                3,
                new System.Random(8)).Choices;

            Assert.That(ContainsRareOrBetter(dealt), Is.True);
            Assert.That(Contains(dealt, bump), Is.True);
            Object.DestroyImmediate(heal);
            Object.DestroyImmediate(otherHeal);
        }

        [Test]
        public void FeaturedSlot_PrefersTheLeaningTag()
        {
            var mana = new RankedBoon("mana", BoonRarity.Rare, 4, BuildTag.Mana);
            var health = new RankedBoon("health", BoonRarity.Rare, 4, BuildTag.Health);
            var firstHeal = Heal("Mending");
            var secondHeal = Heal("Second Wind");
            var sympathy = new Sympathy(BuildTag.Mana);
            var candidates = new List<OfferingChoice>
            {
                OfferingChoice.FromBoon(health, 1),
                OfferingChoice.FromBoon(mana, 1),
                OfferingChoice.FromHeal(firstHeal),
                OfferingChoice.FromHeal(secondHeal),
            };

            for (var seed = 0; seed < 12; seed++)
            {
                var dealt = OfferingDeal.Draw(
                    candidates,
                    OfferingEncounter.Horde,
                    sympathy,
                    null,
                    3,
                    new System.Random(seed)).Choices;
                Assert.That(Contains(dealt, mana), Is.True, "seed " + seed);
                Assert.That(Contains(dealt, health), Is.False, "seed " + seed);
            }

            Object.DestroyImmediate(firstHeal);
            Object.DestroyImmediate(secondHeal);
        }

        [Test]
        public void FeaturedSlot_PrefersANamedAbilityLean()
        {
            var skyfall = new RankedBoon("skyfall", BoonRarity.Rare, 4, BuildTag.Skyfall);
            var weapon = new RankedBoon("weapon", BoonRarity.Rare, 4, BuildTag.Weapon);
            var firstHeal = Heal("Mending");
            var secondHeal = Heal("Second Wind");
            var sympathy = new Sympathy(BuildTag.Skyfall);
            var candidates = new List<OfferingChoice>
            {
                OfferingChoice.FromBoon(weapon, 1),
                OfferingChoice.FromBoon(skyfall, 1),
                OfferingChoice.FromHeal(firstHeal),
                OfferingChoice.FromHeal(secondHeal),
            };

            for (var seed = 0; seed < 12; seed++)
            {
                var dealt = OfferingDeal.Draw(
                    candidates,
                    OfferingEncounter.Horde,
                    sympathy,
                    null,
                    3,
                    new System.Random(seed)).Choices;
                Assert.That(Contains(dealt, skyfall), Is.True, "seed " + seed);
                Assert.That(Contains(dealt, weapon), Is.False, "seed " + seed);
            }

            Object.DestroyImmediate(firstHeal);
            Object.DestroyImmediate(secondHeal);
        }

        [Test]
        public void FeaturedSlot_SkipsADroppedStatusTag()
        {
            var bleed = new RankedBoon("bleed", BoonRarity.Rare, 4, BuildTag.Bleed);
            var weapon = new RankedBoon("weapon", BoonRarity.Rare, 4, BuildTag.Weapon);
            var firstHeal = Heal("Mending");
            var secondHeal = Heal("Second Wind");
            var sympathy = new Sympathy(new[] { BuildTag.Bleed }, new[] { BuildTag.Weapon });
            var mixed = new RankedBoon("mixed", BoonRarity.Rare, 4, BuildTag.Bleed, BuildTag.Weapon);
            var candidates = new List<OfferingChoice>
            {
                OfferingChoice.FromBoon(mixed, 1),
                OfferingChoice.FromBoon(bleed, 1),
                OfferingChoice.FromBoon(weapon, 1),
                OfferingChoice.FromHeal(firstHeal),
                OfferingChoice.FromHeal(secondHeal),
            };

            for (var seed = 0; seed < 12; seed++)
            {
                var dealt = OfferingDeal.Draw(
                    candidates,
                    OfferingEncounter.Horde,
                    sympathy,
                    null,
                    3,
                    new System.Random(seed)).Choices;
                Assert.That(Contains(dealt, bleed), Is.True, "seed " + seed);
                Assert.That(Contains(dealt, mixed), Is.False, "seed " + seed);
            }

            Object.DestroyImmediate(firstHeal);
            Object.DestroyImmediate(secondHeal);
        }

        [Test]
        public void PassedEpic_IsForcedIntoTheNextEliteFeature()
        {
            var player = new GameObject(nameof(OfferingDealTests));
            var pity = player.AddComponent<TakenBoonBehaviour>();
            var passed = new RankedBoon("passed-epic", BoonRarity.Epic, 1, BuildTag.Mana);
            var other = new RankedBoon("other-epic", BoonRarity.Epic, 1, BuildTag.Health);
            pity.NoteEpic(passed.Id, false);
            pity.NoteEpic("someone-else", false);
            Assert.That(pity.TryForcedEpic(out _), Is.False);

            pity.NoteEpic(passed.Id, false);
            pity.NoteEpic(passed.Id, false);
            var heal = Heal("Mending");
            var otherHeal = Heal("Vital Surge");
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice>
                {
                    OfferingChoice.FromBoon(other, 1),
                    OfferingChoice.FromBoon(passed, 1),
                    OfferingChoice.FromHeal(heal),
                    OfferingChoice.FromHeal(otherHeal),
                },
                OfferingEncounter.Elite,
                null,
                pity,
                3,
                new System.Random(2)).Choices;

            Assert.That(Contains(dealt, passed), Is.True);
            Assert.That(Contains(dealt, other), Is.False);
            Object.DestroyImmediate(heal);
            Object.DestroyImmediate(otherHeal);
            Object.DestroyImmediate(player);
        }

        [Test]
        public void EliteHand_DealsAFirstRankUniqueUncommon()
        {
            var unique = new RankedBoon("unique-uncommon", BoonRarity.Uncommon, 1, BuildTag.Health);
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice> { OfferingChoice.FromBoon(unique, 1) },
                OfferingEncounter.Elite,
                null,
                null,
                3,
                new System.Random(3)).Choices;

            Assert.That(Contains(dealt, unique), Is.True);
            Assert.That(dealt[0].OfferRank, Is.EqualTo(1));
        }

        [Test]
        public void EliteHand_DealsALaterRankOfAStackableUncommon()
        {
            var stackable = new RankedBoon("stackable-uncommon", BoonRarity.Uncommon, 3, BuildTag.Health);
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice> { OfferingChoice.FromBoon(stackable, 2) },
                OfferingEncounter.Elite,
                null,
                null,
                3,
                new System.Random(6)).Choices;

            Assert.That(Contains(dealt, stackable), Is.True);
            Assert.That(dealt[0].OfferRank, Is.EqualTo(2));
        }

        [Test]
        public void EliteHand_AlwaysContainsARareOrBetterCard()
        {
            var uncommon = new RankedBoon("uncommon", BoonRarity.Uncommon, 1, BuildTag.Health);
            var rare = new RankedBoon("rare", BoonRarity.Rare, 1, BuildTag.Health);
            var heal = Heal("Mending");
            var otherHeal = Heal("Second Wind");
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice>
                {
                    OfferingChoice.FromBoon(uncommon, 1),
                    OfferingChoice.FromBoon(rare, 1),
                    OfferingChoice.FromHeal(heal),
                    OfferingChoice.FromHeal(otherHeal),
                },
                OfferingEncounter.Elite,
                null,
                null,
                3,
                new System.Random(4)).Choices;

            Assert.That(ContainsRareOrBetter(dealt), Is.True);
            Assert.That(Contains(dealt, rare), Is.True);
            Object.DestroyImmediate(heal);
            Object.DestroyImmediate(otherHeal);
        }

        [Test]
        public void EliteFeatured_CanDealARare()
        {
            var rare = new RankedBoon("featured-rare", BoonRarity.Rare, 1, BuildTag.Dash);
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice> { OfferingChoice.FromBoon(rare, 1) },
                OfferingEncounter.Elite,
                null,
                null,
                3,
                new System.Random(5)).Choices;

            Assert.That(Contains(dealt, rare), Is.True);
        }

        [Test]
        public void EliteHand_DealsFirstRankAegis()
        {
            var aegis = new RankedBoon("mana-barrier", BoonRarity.Rare, 4, BuildTag.Mana);
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice> { OfferingChoice.FromBoon(aegis, 1) },
                OfferingEncounter.Elite,
                null,
                null,
                3,
                new System.Random(11)).Choices;

            Assert.That(Contains(dealt, aegis), Is.True);
            Assert.That(dealt[0].OfferRank, Is.EqualTo(1));
        }

        [Test]
        public void EliteFeatured_CanDealALastRankLegendary()
        {
            var legendary = new RankedBoon("blood-price", BoonRarity.Legendary, 1, BuildTag.Health);
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice> { OfferingChoice.FromBoon(legendary, 1) },
                OfferingEncounter.Elite,
                null,
                null,
                3,
                new System.Random(12)).Choices;

            Assert.That(Contains(dealt, legendary), Is.True);
        }

        [Test]
        public void EliteHealFallback_DoesNotEraseTheLastRareOrBetterCard()
        {
            var uncommon = new RankedBoon("only-uncommon", BoonRarity.Uncommon, 1, BuildTag.Health);
            var rare = new RankedBoon("only-rare", BoonRarity.Rare, 4, BuildTag.Mana);
            var heal = Heal("Mending");
            var otherHeal = Heal("Second Wind");
            var thirdHeal = Heal("Healing Draught");
            for (var seed = 0; seed < 16; seed++)
            {
                var dealt = OfferingDeal.Draw(
                    new List<OfferingChoice>
                    {
                        OfferingChoice.FromBoon(uncommon, 1),
                        OfferingChoice.FromBoon(rare, 1),
                        OfferingChoice.FromHeal(heal),
                        OfferingChoice.FromHeal(otherHeal),
                        OfferingChoice.FromHeal(thirdHeal),
                    },
                    OfferingEncounter.Elite,
                    null,
                    null,
                    3,
                    new System.Random(seed)).Choices;

                Assert.That(ContainsRareOrBetter(dealt), Is.True, "seed " + seed);
                Assert.That(Contains(dealt, rare), Is.True, "seed " + seed);
            }

            Object.DestroyImmediate(heal);
            Object.DestroyImmediate(otherHeal);
            Object.DestroyImmediate(thirdHeal);
        }

        [Test]
        public void LaterEliteHand_StillContainsRareOrBetter_AfterTheUniqueRareIsGone()
        {
            var uncommon = new RankedBoon("stackable-uncommon", BoonRarity.Uncommon, 3, BuildTag.Health);
            var remainingRare = new RankedBoon("remaining-rare", BoonRarity.Rare, 4, BuildTag.Mana);
            var heal = Heal("Mending");
            var otherHeal = Heal("Second Wind");
            var dealt = OfferingDeal.Draw(
                new List<OfferingChoice>
                {
                    OfferingChoice.FromBoon(uncommon, 2),
                    OfferingChoice.FromBoon(remainingRare, 1),
                    OfferingChoice.FromHeal(heal),
                    OfferingChoice.FromHeal(otherHeal),
                },
                OfferingEncounter.Elite,
                null,
                null,
                3,
                new System.Random(13)).Choices;

            Assert.That(ContainsRareOrBetter(dealt), Is.True);
            Assert.That(Contains(dealt, remainingRare), Is.True);
            Object.DestroyImmediate(heal);
            Object.DestroyImmediate(otherHeal);
        }

        [Test]
        public void Draw_ReportsPityChanges_WithoutMutatingPity()
        {
            var pity = new RecordingPity();
            var epic = new RankedBoon("untagged-epic", BoonRarity.Epic, 1, BuildTag.Health);
            var result = OfferingDeal.Draw(
                new List<OfferingChoice> { OfferingChoice.FromBoon(epic, 1) },
                OfferingEncounter.Horde,
                null,
                pity,
                3,
                new System.Random(1));

            Assert.That(pity.OweCalls, Is.EqualTo(0));
            Assert.That(pity.ClearCalls, Is.EqualTo(0));
            Assert.That(result.PityChanges, Is.Not.Empty);
            var featuredOwed = false;
            for (var i = 0; i < result.PityChanges.Count; i++)
            {
                if (result.PityChanges[i].Slot == OfferingSlot.Featured && result.PityChanges[i].Owed)
                {
                    featuredOwed = true;
                }
            }

            Assert.That(featuredOwed, Is.True);
        }

        private static bool Contains(IReadOnlyList<OfferingChoice> dealt, IBoon boon)
        {
            for (var i = 0; i < dealt.Count; i++)
            {
                if (ReferenceEquals(dealt[i].Boon, boon))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool ContainsRareOrBetter(IReadOnlyList<OfferingChoice> dealt)
        {
            for (var i = 0; i < dealt.Count; i++)
            {
                if (dealt[i] != null && dealt[i].IsBoon && dealt[i].Boon.Rarity >= BoonRarity.Rare)
                {
                    return true;
                }
            }

            return false;
        }

        private static HealOffering Heal(string name)
        {
            var heal = ScriptableObject.CreateInstance<HealOffering>();
            heal.name = name;
            return heal;
        }

        private sealed class RankedBoon : IBoon
        {
            private readonly BuildTag[] tags;

            public RankedBoon(string id, BoonRarity rarity, int rankCap, params BuildTag[] tags)
                : this(id, rarity, rankCap, true, tags)
            {
            }

            public RankedBoon(string id, BoonRarity rarity, int rankCap, bool changesFightRule, params BuildTag[] tags)
            {
                this.Id = id;
                this.Rarity = rarity;
                this.RankCap = rankCap;
                this.ChangesFightRule = changesFightRule;
                this.tags = tags ?? System.Array.Empty<BuildTag>();
            }

            public string Id { get; }

            public string DisplayName => this.Id;

            public string Description => this.Id;

            public Sprite Icon => null;

            public BoonKind Kind => BoonKind.Relic;

            public IReadOnlyList<BuildTag> Tags => this.tags;

            public BoonRarity Rarity { get; }

            public int RankCap { get; }

            public bool ChangesFightRule { get; }

            public bool CanApply(IRunHost host)
            {
                return true;
            }

            public void Apply(IRunHost host)
            {
            }
        }

        private sealed class RecordingPity : IOfferingPity
        {
            public int OweCalls { get; private set; }

            public int ClearCalls { get; private set; }

            public bool HasOwed(OfferingEncounter encounter, OfferingSlot slot)
            {
                return false;
            }

            public void Owe(OfferingEncounter encounter, OfferingSlot slot)
            {
                this.OweCalls++;
            }

            public void ClearOwed(OfferingEncounter encounter, OfferingSlot slot)
            {
                this.ClearCalls++;
            }

            public void NoteEpic(string boonId, bool taken)
            {
            }

            public bool TryForcedEpic(out string boonId)
            {
                boonId = null;
                return false;
            }
        }

        private sealed class Sympathy : IDraftSympathy
        {
            public Sympathy(params BuildTag[] lean)
                : this(lean, System.Array.Empty<BuildTag>())
            {
            }

            public Sympathy(BuildTag[] lean, BuildTag[] drop)
            {
                this.LeanToward = lean;
                this.Drop = drop ?? System.Array.Empty<BuildTag>();
            }

            public bool IsArmed => true;

            public IReadOnlyList<BuildTag> LeanToward { get; }

            public IReadOnlyList<BuildTag> Drop { get; }

            public void Arm(IReadOnlyList<BuildTag> leanToward, IReadOnlyList<BuildTag> drop)
            {
            }

            public void Disarm()
            {
            }
        }
    }
}
