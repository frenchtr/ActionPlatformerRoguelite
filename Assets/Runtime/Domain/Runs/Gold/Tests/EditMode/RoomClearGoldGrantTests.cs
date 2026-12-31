using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs.Gold
{
    public class RoomClearGoldGrantTests
    {
        [Test]
        public void RoomCleared_WithoutOptIn_DoesNotGrant()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            using var grant = new RoomClearGoldGrant(bus, wallet, 25);

            bus.Publish(new RoomClearedSignal { RoomId = "HordeStub" });

            Assert.AreEqual(0, wallet.Balance);
        }

        [Test]
        public void RoomCleared_WhenGrantFlatGold_GrantsFlatAmount()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            using var grant = new RoomClearGoldGrant(bus, wallet, 25);

            bus.Publish(new RoomClearedSignal { RoomId = "EventStub", GrantFlatGold = true });

            Assert.AreEqual(25, wallet.Balance);
        }

        [Test]
        public void RoomCleared_AppliesGoldMultiplier()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            using var grant = new RoomClearGoldGrant(bus, wallet, 25, () => 1.5f);

            bus.Publish(new RoomClearedSignal { RoomId = "EventStub", GrantFlatGold = true });

            Assert.AreEqual(38, wallet.Balance);
        }

        [Test]
        public void RoomCleared_WhenSuppressGoldReward_DoesNotGrant()
        {
            var bus = new SignalBus();
            var wallet = new GoldWallet();
            using var grant = new RoomClearGoldGrant(bus, wallet, 25);

            bus.Publish(new RoomClearedSignal
            {
                RoomId = "ShopStub",
                GrantFlatGold = true,
                SuppressGoldReward = true,
            });

            Assert.AreEqual(0, wallet.Balance);
        }
    }
}
