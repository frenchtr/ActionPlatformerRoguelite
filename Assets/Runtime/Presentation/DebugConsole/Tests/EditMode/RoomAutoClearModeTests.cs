using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.Signals;
using UnityEngine;
using RoomShell = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.DebugConsole.Tests.EditMode
{
    public class RoomAutoClearModeTests
    {
        [Test]
        public void Enable_ClearsSealedRoomsOnEnter_AndIgnoresTheOthers()
        {
            var cleared = new List<string>();
            var mode = new RoomAutoClearMode(cleared.Add);
            var bus = new SignalBus();
            var hordeGo = new GameObject("Horde");
            var shopGo = new GameObject("Shop");
            var homeGo = new GameObject("Home");
            try
            {
                var horde = hordeGo.AddComponent<RoomShell>();
                horde.Configure(RoomType.Horde, "Horde_01");
                var shop = shopGo.AddComponent<RoomShell>();
                shop.Configure(RoomType.Shop, "Shop_01");
                var home = homeGo.AddComponent<RoomShell>();
                home.Configure(RoomType.Home, "Home");

                mode.Enable(bus);
                Assert.That(mode.Enabled, Is.True);

                bus.Publish(new RoomEnteredSignal { Room = shop });
                bus.Publish(new RoomEnteredSignal { Room = home });
                bus.Publish(new RoomEnteredSignal { Room = horde });
                bus.Publish(new RoomEnteredSignal { Room = null });

                Assert.That(cleared, Is.EqualTo(new[] { "Horde_01" }));

                mode.Disable();
                Assert.That(mode.Enabled, Is.False);

                bus.Publish(new RoomEnteredSignal { Room = horde });

                Assert.That(cleared, Is.EqualTo(new[] { "Horde_01" }));
            }
            finally
            {
                Object.DestroyImmediate(hordeGo);
                Object.DestroyImmediate(shopGo);
                Object.DestroyImmediate(homeGo);
            }
        }

        [Test]
        public void Enable_OnTheSameBus_DoesNotSubscribeTwice()
        {
            var cleared = new List<string>();
            var mode = new RoomAutoClearMode(cleared.Add);
            var bus = new SignalBus();
            var hordeGo = new GameObject("Horde");
            try
            {
                var horde = hordeGo.AddComponent<RoomShell>();
                horde.Configure(RoomType.Elite, "Elite_01");

                mode.Enable(bus);
                mode.Enable(bus);
                bus.Publish(new RoomEnteredSignal { Room = horde });

                Assert.That(cleared, Is.EqualTo(new[] { "Elite_01" }));
            }
            finally
            {
                mode.Disable();
                Object.DestroyImmediate(hordeGo);
            }
        }
    }
}
