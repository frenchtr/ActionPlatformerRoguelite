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
    public class OfferingSlotRulesTests
    {
        [Test]
        public void Common_FillsOnlyCommonSlots()
        {
            var boon = new RankedBoon(BoonRarity.Common, 0, BuildTag.Health);
            Assert.That(OfferingSlotRules.Allows(boon, 4, OfferingSlot.Common, OfferingEncounter.Horde, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 4, OfferingSlot.Featured, OfferingEncounter.Horde, null), Is.False);
        }

        [Test]
        public void Uncommon_FillsTheHordeFeature_AndTheEliteUncommonSlot()
        {
            var boon = new RankedBoon(BoonRarity.Uncommon, 3);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Featured, OfferingEncounter.Horde, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Uncommon, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 2, OfferingSlot.Uncommon, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 2, OfferingSlot.Featured, OfferingEncounter.Horde, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Rare, OfferingEncounter.Elite, null), Is.False);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Featured, OfferingEncounter.Elite, null), Is.False);
        }

        [Test]
        public void UniqueUncommon_FillsTheEliteUncommonSlotAtFirstRank()
        {
            var boon = new RankedBoon(BoonRarity.Uncommon, 1);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Uncommon, OfferingEncounter.Elite, null), Is.True);
        }

        [Test]
        public void Rare_SavesItsLastRankForEliteOrBoss()
        {
            var boon = new RankedBoon(BoonRarity.Rare, 4);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Featured, OfferingEncounter.Horde, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Rare, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 2, OfferingSlot.Rare, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 2, OfferingSlot.Rare, OfferingEncounter.Boss, null), Is.False);
            Assert.That(OfferingSlotRules.Allows(boon, 4, OfferingSlot.Featured, OfferingEncounter.Horde, null), Is.False);
            Assert.That(OfferingSlotRules.Allows(boon, 4, OfferingSlot.Rare, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 4, OfferingSlot.Rare, OfferingEncounter.Boss, null), Is.True);
        }

        [Test]
        public void Rare_FillsEliteFeaturedAtAnyRank()
        {
            var boon = new RankedBoon(BoonRarity.Rare, 4);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Featured, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 4, OfferingSlot.Featured, OfferingEncounter.Elite, null), Is.True);
        }

        [Test]
        public void FirstRankAegis_FillsTheEliteRareSlot()
        {
            var aegis = new RankedBoon(BoonRarity.Rare, 4);
            Assert.That(OfferingSlotRules.Allows(aegis, 1, OfferingSlot.Rare, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(aegis, 1, OfferingSlot.Featured, OfferingEncounter.Elite, null), Is.True);
        }

        [Test]
        public void Rank_DoesNotGateEliteSlots()
        {
            var rare = new RankedBoon(BoonRarity.Rare, 4);
            var uncommon = new RankedBoon(BoonRarity.Uncommon, 3);
            Assert.That(OfferingSlotRules.Allows(uncommon, 1, OfferingSlot.Uncommon, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(uncommon, 3, OfferingSlot.Uncommon, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(rare, 1, OfferingSlot.Rare, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(rare, 3, OfferingSlot.Rare, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(rare, 1, OfferingSlot.Featured, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(rare, 4, OfferingSlot.Featured, OfferingEncounter.Elite, null), Is.True);
        }

        [Test]
        public void Epic_NeedsArmedSympathyForAnEarlyRank()
        {
            var boon = new RankedBoon(BoonRarity.Epic, 1, BuildTag.Mana);
            var sympathy = new Sympathy(BuildTag.Mana);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Featured, OfferingEncounter.Horde, null), Is.False);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Featured, OfferingEncounter.Horde, sympathy), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Featured, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Epic, OfferingEncounter.Boss, null), Is.True);
        }

        [Test]
        public void Legendary_LastRank_FillsEliteFeaturedAndBoss()
        {
            var boon = new RankedBoon(BoonRarity.Legendary, 1, BuildTag.Health);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Featured, OfferingEncounter.Elite, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Legendary, OfferingEncounter.Boss, null), Is.True);
            Assert.That(OfferingSlotRules.Allows(boon, 1, OfferingSlot.Featured, OfferingEncounter.Horde, null), Is.False);
        }

        private sealed class RankedBoon : IBoon
        {
            private readonly BuildTag[] tags;

            public RankedBoon(BoonRarity rarity, int rankCap, params BuildTag[] tags)
            {
                this.Rarity = rarity;
                this.RankCap = rankCap;
                this.tags = tags ?? System.Array.Empty<BuildTag>();
            }

            public string Id => this.Rarity.ToString();

            public string DisplayName => this.Id;

            public string Description => this.Id;

            public Sprite Icon => null;

            public BoonKind Kind => BoonKind.Relic;

            public IReadOnlyList<BuildTag> Tags => this.tags;

            public BoonRarity Rarity { get; }

            public int RankCap { get; }

            public bool CanApply(IRunHost host)
            {
                return true;
            }

            public void Apply(IRunHost host)
            {
            }
        }

        private sealed class Sympathy : IDraftSympathy
        {
            public Sympathy(params BuildTag[] lean)
            {
                this.LeanToward = lean;
                this.Drop = System.Array.Empty<BuildTag>();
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
