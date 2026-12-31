using System.Collections.Generic;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using RoomIdentity = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.RemainingWaves;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Encounters.RemainingWaves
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
        public void Enter_ShowsTheSnapshotThatArmedBeforeTheEnterSignal()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RemainingWavesPresenter(view, bus);
            presenter.Initialize();

            bus.Publish(Progress("TeachingHorde", 0, 1, true));
            Assert.That(view.ShowCount, Is.EqualTo(0));

            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Horde, "TeachingHorde") });

            Assert.That(view.Visible, Is.True);
            Assert.That(view.Completed, Is.EqualTo(0));
            Assert.That(view.Total, Is.EqualTo(1));
            Assert.That(view.Fill, Is.EqualTo(0f));
            Assert.That(view.Immediate, Is.True);

            bus.Publish(Progress("TeachingHorde", 1, 1, true));

            Assert.That(view.Completed, Is.EqualTo(1));
            Assert.That(view.Fill, Is.EqualTo(1f));
            Assert.That(view.Immediate, Is.False);
            Assert.That(view.Visible, Is.True);
            Assert.That(view.DismissCount, Is.EqualTo(1));
            presenter.Dispose();
        }

        [Test]
        public void Enter_NextRoom_ShowsItsCachedOpeningSnapshotWhileThePreviousOutroIsLatest()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RemainingWavesPresenter(view, bus);
            presenter.Initialize();

            bus.Publish(Progress("Horde_02", 0, 3, true));
            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Horde, "Horde_01") });
            bus.Publish(Progress("Horde_01", 0, 2, true));
            bus.Publish(Progress("Horde_01", 2, 2, true));
            Assert.That(view.DismissCount, Is.EqualTo(1));

            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Horde, "Horde_02") });

            Assert.That(view.Visible, Is.True);
            Assert.That(view.Completed, Is.EqualTo(0));
            Assert.That(view.Total, Is.EqualTo(3));
            Assert.That(view.Fill, Is.EqualTo(0f));
            Assert.That(view.Immediate, Is.True);
            presenter.Dispose();
        }

        [Test]
        public void Horde_StepsTheFillAsWavesAreCompleted()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RemainingWavesPresenter(view, bus);
            presenter.Initialize();
            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Horde, "Horde_01") });
            bus.Publish(Progress("Horde_01", 0, 4, true));

            Assert.That(view.Completed, Is.EqualTo(0));
            Assert.That(view.Total, Is.EqualTo(4));
            Assert.That(view.Fill, Is.EqualTo(0f));
            Assert.That(view.Immediate, Is.True);

            bus.Publish(Progress("Horde_01", 1, 4, true));

            Assert.That(view.Completed, Is.EqualTo(1));
            Assert.That(view.Fill, Is.EqualTo(0.25f).Within(0.0001f));
            Assert.That(view.Immediate, Is.False);
            presenter.Dispose();
        }

        [Test]
        public void Elite_ShowsCompletedOutOfTotal()
        {
            var view = new FakeView();
            var bus = new SignalBus();
            var presenter = new RemainingWavesPresenter(view, bus);
            presenter.Initialize();
            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Elite, "Elite_01") });
            bus.Publish(Progress("Elite_01", 1, 3, true));

            Assert.That(view.ShowCount, Is.EqualTo(1));
            Assert.That(view.Completed, Is.EqualTo(1));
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
            bus.Publish(Progress("Horde_01", 0, 4, true));
            Assert.That(view.ShowCount, Is.EqualTo(1));

            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Shop, "Shop") });
            bus.Publish(Progress("Shop", 0, 4, true));
            Assert.That(view.Visible, Is.False);

            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Home, "Hub") });
            bus.Publish(Progress("Hub", 0, 1, true));
            Assert.That(view.Visible, Is.False);

            bus.Publish(new RoomEnteredSignal { Room = this.CreateRoom(RoomType.Boss, "Boss") });
            bus.Publish(Progress("Boss", 0, 1, true));
            Assert.That(view.Visible, Is.False);
            Assert.That(view.ShowCount, Is.EqualTo(1));
            presenter.Dispose();
        }

        [Test]
        public void EndlessHides_AndAFinishedFightStaysFull()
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
            bus.Publish(Progress("Elite_01", 2, 2, true));

            Assert.That(view.Visible, Is.True);
            Assert.That(view.Completed, Is.EqualTo(2));
            Assert.That(view.Fill, Is.EqualTo(1f));
            Assert.That(view.DismissCount, Is.EqualTo(1));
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
            bus.Publish(Progress("Horde_02", 1, 2, true));
            bus.Publish(Progress("Horde_01", 0, 4, false));
            bus.Publish(Progress("Horde_01", 1, 4, true));

            Assert.That(view.Visible, Is.True);
            Assert.That(view.Completed, Is.EqualTo(1));
            Assert.That(view.Total, Is.EqualTo(2));
            Assert.That(view.ShowCount, Is.EqualTo(1));
            presenter.Dispose();
        }

        private static WaveProgressSignal Progress(string roomId, int completed, int total, bool show)
        {
            return new WaveProgressSignal
            {
                RoomId = roomId,
                Completed = completed,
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

            public int Completed { get; private set; }

            public int Total { get; private set; }

            public float Fill { get; private set; }

            public bool Immediate { get; private set; }

            public bool Visible { get; private set; }

            public int DismissCount { get; private set; }

            public void Show(int completed, int total, float fill, bool immediate)
            {
                this.ShowCount++;
                this.Completed = completed;
                this.Total = total;
                this.Fill = fill;
                this.Immediate = immediate;
                this.Visible = true;
            }

            public void Dismiss()
            {
                this.DismissCount++;
            }

            public void Hide()
            {
                this.HideCount++;
                this.Visible = false;
            }
        }
    }
}
