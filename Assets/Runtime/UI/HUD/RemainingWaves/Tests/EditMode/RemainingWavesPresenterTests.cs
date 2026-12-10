using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using RoomIdentity = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RemainingWaves;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.UI.HUD.RemainingWaves
{
    public class RemainingWavesPresenterTests
    {
        private readonly List<Object> created = new();

        [TearDown]
        public void TearDown()
        {
            for (var i = this.created.Count - 1; i >= 0; i--)
            {
                if (this.created[i] != null)
                {
                    Object.DestroyImmediate(this.created[i]);
                }
            }

            this.created.Clear();
        }
        [Test]
        public void Horde_ShowsTheOpeningFraction_ThenStepsOnTheNextClear()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RemainingWavesPresenter(view, bus);
            presenter.Initialize();
            Assert.That(view.HideCount, Is.EqualTo(1));

            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Horde, "Horde_01") });
            Assert.That(view.HideCount, Is.EqualTo(2));
            Assert.That(view.ShowCount, Is.EqualTo(0));

            bus.Publish(Progress("Horde_01", 4, 4, true));

            Assert.That(view.ShowCount, Is.EqualTo(1));
            Assert.That(view.Remaining, Is.EqualTo(4));
            Assert.That(view.Total, Is.EqualTo(4));
            Assert.That(view.Fill, Is.EqualTo(0f));
            Assert.That(view.Immediate, Is.True);

            bus.Publish(Progress("Horde_01", 3, 4, true));

            Assert.That(view.ShowCount, Is.EqualTo(2));
            Assert.That(view.Remaining, Is.EqualTo(3));
            Assert.That(view.Total, Is.EqualTo(4));
            Assert.That(view.Fill, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(view.Immediate, Is.False);
            presenter.Dispose();
        }

        [Test]
        public void Elite_ShowsTheFraction()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RemainingWavesPresenter(view, bus);
            presenter.Initialize();
            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Elite, "Elite_01") });
            bus.Publish(Progress("Elite_01", 2, 3, true));

            Assert.That(view.ShowCount, Is.EqualTo(1));
            Assert.That(view.Remaining, Is.EqualTo(2));
            Assert.That(view.Total, Is.EqualTo(3));
            Assert.That(view.Fill, Is.EqualTo(1f / 3f).Within(0.0001f));
            presenter.Dispose();
        }

        [Test]
        public void ShopHomeAndBoss_HideAndIgnoreProgress()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RemainingWavesPresenter(view, bus);
            presenter.Initialize();
            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Horde, "Horde_01") });
            bus.Publish(Progress("Horde_01", 4, 4, true));
            Assert.That(view.ShowCount, Is.EqualTo(1));

            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Shop, "Shop") });
            bus.Publish(Progress("Shop", 4, 4, true));
            Assert.That(view.Visible, Is.False);

            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Home, "Hub") });
            bus.Publish(Progress("Hub", 1, 1, true));
            Assert.That(view.Visible, Is.False);

            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Boss, "Boss") });
            bus.Publish(Progress("Boss", 1, 1, true));
            Assert.That(view.Visible, Is.False);
            Assert.That(view.ShowCount, Is.EqualTo(1));
            presenter.Dispose();
        }

        [Test]
        public void EndlessAndClear_HideTheCurrentFight()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RemainingWavesPresenter(view, bus);
            presenter.Initialize();
            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Horde, "Endless") });
            bus.Publish(Progress("Endless", 0, 3, false));

            Assert.That(view.Visible, Is.False);
            Assert.That(view.ShowCount, Is.EqualTo(0));

            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Elite, "Elite_01") });
            bus.Publish(Progress("Elite_01", 1, 2, true));
            Assert.That(view.Visible, Is.True);

            bus.Publish(Progress("Elite_01", 0, 2, false));
            Assert.That(view.Visible, Is.False);
            presenter.Dispose();
        }

        [Test]
        public void StaleRoomId_IsIgnored()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RemainingWavesPresenter(view, bus);
            presenter.Initialize();
            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Horde, "Horde_02") });
            bus.Publish(Progress("Horde_02", 2, 2, true));
            bus.Publish(Progress("Horde_01", 0, 4, false));
            bus.Publish(Progress("Horde_01", 1, 4, true));

            Assert.That(view.Visible, Is.True);
            Assert.That(view.Remaining, Is.EqualTo(2));
            Assert.That(view.Total, Is.EqualTo(2));
            Assert.That(view.ShowCount, Is.EqualTo(1));
            presenter.Dispose();
        }

        private static WaveProgressSignal Progress(string roomId, int remaining, int total, bool show)
        {
            return new WaveProgressSignal
            {
                RoomId = roomId,
                Remaining = remaining,
                Total = total,
                Show = show,
            };
        }

        private RoomIdentity CreateRoom(RoomType type, string id)
        {
            var roomObject = new GameObject(id);
            this.created.Add(roomObject);
            var room = roomObject.AddComponent<RoomIdentity>();
            room.Configure(type, id);
            return room;
        }

        private sealed class FakeView : IRemainingWavesView
        {
            public int ShowCount { get; private set; }

            public int HideCount { get; private set; }

            public int Remaining { get; private set; }

            public int Total { get; private set; }

            public float Fill { get; private set; }

            public bool Immediate { get; private set; }

            public bool Visible { get; private set; }

            public void Show(int remaining, int total, float fill, bool immediate)
            {
                this.ShowCount++;
                this.Remaining = remaining;
                this.Total = total;
                this.Fill = fill;
                this.Immediate = immediate;
                this.Visible = true;
            }

            public void Hide()
            {
                this.HideCount++;
                this.Visible = false;
            }
        }
    }
}
