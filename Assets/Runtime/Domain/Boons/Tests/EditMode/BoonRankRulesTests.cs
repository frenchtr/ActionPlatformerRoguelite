using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Application.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Content.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Boons
{
    public class BoonRankRulesTests
    {
        [Test]
        public void Apply_AdvancesRank_UntilTheCap()
        {
            var player = new GameObject(nameof(BoonRankRulesTests));
            var stacks = player.AddComponent<TakenBoonBehaviour>();
            var inventory = new RelicInventory();
            var host = new Host(inventory, stacks);
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            relic.name = "stacked";
            Set(relic, "id", "stacked");
            Set(relic, "maxStacks", 3);

            relic.Apply(host);
            relic.Apply(host);

            Assert.That(stacks.Count(relic), Is.EqualTo(2));
            Assert.That(inventory.Relics.Count, Is.EqualTo(1));
            Assert.That(relic.CanApply(host), Is.True);

            relic.Apply(host);

            Assert.That(stacks.Count(relic), Is.EqualTo(3));
            Assert.That(relic.CanApply(host), Is.False);
            Assert.That(relic.RankCap, Is.EqualTo(3));

            Object.DestroyImmediate(relic);
            Object.DestroyImmediate(player);
        }

        [Test]
        public void OwnedSingleTake_CannotApply_UntilTheInventoryIsCleared()
        {
            var inventory = new RelicInventory();
            var relic = ScriptableObject.CreateInstance<RelicDefinition>();
            Set(relic, "id", "once");
            Set(relic, "maxStacks", 1);
            Assert.That(inventory.TryAdd(relic), Is.True);

            var host = new Host(inventory, null);

            Assert.That(relic.CanApply(host), Is.False);
            inventory.Clear();
            Assert.That(relic.CanApply(host), Is.True);

            Object.DestroyImmediate(relic);
        }

        [Test]
        public void UncappedCommon_KeepsAStackCount()
        {
            var player = new GameObject("stacks");
            var stacks = player.AddComponent<TakenBoonBehaviour>();
            var host = new Host(null, stacks);
            var boon = ScriptableObject.CreateInstance<StatUpgradeBoon>();
            boon.name = "common";
            Set(boon, "maxStacks", 0);
            Set(boon, "isUnique", false);

            Assert.That(boon.RankCap, Is.EqualTo(0));
            Assert.That(boon.Rarity, Is.EqualTo(BoonRarity.Common));
            BoonOfferRules.Note(host, boon, 0);
            BoonOfferRules.Note(host, boon, 0);

            Assert.That(BoonOfferRules.StackCount(host, boon), Is.EqualTo(2));
            Assert.That(BoonOfferRules.Allows(host, boon, 0, WeaponOfferFilter.Any, null, VerbLock.None, null), Is.True);

            Object.DestroyImmediate(boon);
            Object.DestroyImmediate(player);
        }

        private static void Set(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private sealed class Host : IRunHost
        {
            private readonly IRelicInventory inventory;
            private readonly TakenBoonBehaviour stacks;

            public Host(IRelicInventory inventory, TakenBoonBehaviour stacks)
            {
                this.inventory = inventory;
                this.stacks = stacks;
            }

            public bool TryGet<T>(out T capability) where T : class
            {
                if (this.inventory is T inventoryCapability)
                {
                    capability = inventoryCapability;
                    return true;
                }

                if (this.stacks is T stackCapability)
                {
                    capability = stackCapability;
                    return true;
                }

                capability = null;
                return false;
            }
        }
    }
}
