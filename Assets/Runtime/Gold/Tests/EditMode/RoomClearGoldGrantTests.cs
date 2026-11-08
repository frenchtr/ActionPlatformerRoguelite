using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Gold
{
    public class RoomClearGoldGrantTests
    {
        [Test]
        public void RoomCleared_GrantsFlatAmount()
        {
            var bus = new SignalBus();
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
            using var grant = new RoomClearGoldGrant(bus, wallet, 25);

            bus.Publish(new RoomClearedSignal { RoomId = "HordeStub" });

            Assert.AreEqual(25, wallet.Balance);
            Object.DestroyImmediate(wallet);
        }

        [Test]
        public void RoomCleared_WhenSuppressGoldReward_DoesNotGrant()
        {
            var bus = new SignalBus();
            var wallet = ScriptableObject.CreateInstance<GoldWallet>();
            using var grant = new RoomClearGoldGrant(bus, wallet, 25);

            bus.Publish(new RoomClearedSignal
            {
                RoomId = "ShopStub",
                SuppressGoldReward = true,
            });

            Assert.AreEqual(0, wallet.Balance);
            Object.DestroyImmediate(wallet);
        }
    }
}
