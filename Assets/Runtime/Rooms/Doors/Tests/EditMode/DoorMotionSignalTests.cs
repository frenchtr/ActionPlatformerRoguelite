using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors.Tests.EditMode
{
    public class DoorMotionSignalTests
    {
        private ScriptableSignalBus bus;
        private GameObject doorGo;
        private Door door;

        [SetUp]
        public void SetUp()
        {
            this.bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();

            this.doorGo = new GameObject("TestDoor");
            var leafGo = new GameObject("Leaf");
            leafGo.transform.SetParent(this.doorGo.transform, false);

            this.door = this.doorGo.AddComponent<Door>();
            SetPrivate(this.door, "leafTransform", leafGo.transform);
            SetPrivate(this.door, "signalBus", this.bus);
            SetPrivate(this.door, "openTransition", CreateTransition(new Vector3(0f, 8f, 0f), 0.01f));
            SetPrivate(this.door, "closeTransition", CreateTransition(Vector3.zero, 0.01f));
        }

        [TearDown]
        public void TearDown()
        {
            if (this.doorGo != null)
            {
                Object.DestroyImmediate(this.doorGo);
            }

            if (this.bus != null)
            {
                Object.DestroyImmediate(this.bus);
            }
        }

        [Test]
        public async Task Open_AnimateFalse_PublishesOpeningBeforeOpened()
        {
            var order = new List<string>();
            ((ISignalBus)this.bus).Subscribe<DoorOpeningSignal>(_ => order.Add("opening"));
            ((ISignalBus)this.bus).Subscribe<DoorOpenedSignal>(_ => order.Add("opened"));

            await this.door.Open(animate: false);

            CollectionAssert.AreEqual(new[] { "opening", "opened" }, order);
            Assert.That(this.door.CurrentState, Is.EqualTo(DoorState.Open));
        }

        [Test]
        public async Task Close_AnimateFalse_PublishesClosingBeforeClosed()
        {
            await this.door.Open(animate: false);

            var order = new List<string>();
            ((ISignalBus)this.bus).Subscribe<DoorClosingSignal>(_ => order.Add("closing"));
            ((ISignalBus)this.bus).Subscribe<DoorClosedSignal>(_ => order.Add("closed"));

            await this.door.Close(animate: false);

            CollectionAssert.AreEqual(new[] { "closing", "closed" }, order);
            Assert.That(this.door.CurrentState, Is.EqualTo(DoorState.Closed));
        }

        [Test]
        public async Task LockedDoor_Open_PublishesNoOpeningOrOpenedSignals()
        {
            this.door.Lock(animate: false);

            var openingCount = 0;
            var openedCount = 0;
            ((ISignalBus)this.bus).Subscribe<DoorOpeningSignal>(_ => openingCount++);
            ((ISignalBus)this.bus).Subscribe<DoorOpenedSignal>(_ => openedCount++);

            await this.door.Open(animate: false);

            Assert.That(openingCount, Is.EqualTo(0));
            Assert.That(openedCount, Is.EqualTo(0));
            Assert.That(this.door.IsLocked, Is.True);
            Assert.That(this.door.IsOpen, Is.False);
        }

        private static object CreateTransition(Vector3 destination, float duration)
        {
            var transitionType = typeof(Door).GetNestedType(
                "TransitionData",
                BindingFlags.NonPublic);
            Assert.That(transitionType, Is.Not.Null);

            var transition = System.Activator.CreateInstance(transitionType);
            transitionType.GetField("Destination").SetValue(transition, destination);
            transitionType.GetField("Duration").SetValue(transition, duration);
            return transition;
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}' on {target.GetType().Name}");
            field.SetValue(target, value);
        }
    }
}
