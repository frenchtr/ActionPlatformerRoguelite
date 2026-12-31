using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons.Relics;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Shops;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public class RunsResetOrderTests
    {
        [Test]
        public void ResetForNewRun_ResetsModulesThenHomesApplies()
        {
            var order = new List<string>();
            var coordinator = new RunResetCoordinator();

            coordinator.ResetForNewRun(
                resetGold: () => { },
                resetShops: () => { },
                resetBoons: () => { },
                resetOfferings: () => { },
                resetExperience: () => { },
                resetVitals: () => { },
                applyHomes: () => { },
                order: order);

            Assert.That(
                order,
                Is.EqualTo(
                    new[]
                    {
                        RunResetCoordinator.Gold,
                        RunResetCoordinator.Shops,
                        RunResetCoordinator.Boons,
                        RunResetCoordinator.Offerings,
                        RunResetCoordinator.Experience,
                        RunResetCoordinator.Vitals,
                        RunResetCoordinator.Homes,
                    }));
        }

        [Test]
        public void ResetForNewRun_GoldShopAndBoonOwnersClearTheirOwnState()
        {
            var gold = new GoldWallet();
            gold.Add(40);
            var ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
            ledger.GetOrCreate("shop-a", () => new[] { new ShopStockItem(null, 10) });
            var relics = new RelicInventory();
            var shops = new ShopsStock(ledger);

            var coordinator = new RunResetCoordinator();
            coordinator.ResetForNewRun(
                resetGold: gold.Reset,
                resetShops: shops.ClearStock,
                resetBoons: () => BoonBuild.Clear(new BoonBuildParts { Relics = relics }),
                resetOfferings: null,
                resetExperience: null,
                resetVitals: null,
                applyHomes: () => gold.Add(15));

            Assert.That(gold.Balance, Is.EqualTo(15));
            Assert.That(ledger.ListShopIds(), Is.Empty);
            Assert.That(relics.Relics.Count, Is.EqualTo(0));

            Object.DestroyImmediate(ledger);
        }
    }
}
