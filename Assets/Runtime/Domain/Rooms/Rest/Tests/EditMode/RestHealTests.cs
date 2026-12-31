using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Rooms.Rest;
using TravisRFrench.Signals;
using UnityEngine;
using HealthModel = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Health;
using ManaModel = TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Rest
{
    public sealed class RestHealTests
    {
        private sealed class FakeEntity : IHasHealth, IHasMana
        {
            public IHealth Health { get; set; }

            public IMana Mana { get; set; }
        }

        [Test]
        public void HealthAmountForMaximum_IsTwentyFivePercent()
        {
            Assert.That(RestHeal.HealthAmountForMaximum(100f), Is.EqualTo(25f).Within(0.001f));
            Assert.That(RestHeal.HealthAmountForMaximum(80f), Is.EqualTo(20f).Within(0.001f));
        }

        [Test]
        public void ManaAmountForMaximum_IsFull()
        {
            Assert.That(RestHeal.ManaAmountForMaximum(100f), Is.EqualTo(100f).Within(0.001f));
            Assert.That(RestHeal.ManaAmountForMaximum(40f), Is.EqualTo(40f).Within(0.001f));
        }

        [Test]
        public void AmountHelpers_NonPositive_ReturnZero()
        {
            Assert.That(RestHeal.HealthAmountForMaximum(0f), Is.EqualTo(0f));
            Assert.That(RestHeal.HealthAmountForMaximum(-10f), Is.EqualTo(0f));
            Assert.That(RestHeal.ManaAmountForMaximum(0f), Is.EqualTo(0f));
            Assert.That(RestHeal.ManaAmountForMaximum(-10f), Is.EqualTo(0f));
        }

        [Test]
        public void TryRestore_HealsHealthAndFillsManaOnce()
        {
            var bus = new SignalBus();
            var entity = new FakeEntity();
            var health = new HealthModel(entity, bus, 100f);
            var mana = new ManaModel(entity, bus, 50f);
            entity.Health = health;
            entity.Mana = mana;
            health.TakeDamage(null, 40f, null);
            mana.Spend(null, 35f);
            Assert.That(health.Current.Value, Is.EqualTo(60f).Within(0.001f));
            Assert.That(mana.Current.Value, Is.EqualTo(15f).Within(0.001f));

            var go = new GameObject(nameof(TryRestore_HealsHealthAndFillsManaOnce));
            try
            {
                var box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                var interactable = go.AddComponent<RestHealInteractable>();

                Assert.That(interactable.TryRestore(health, mana), Is.True);
                Assert.That(health.Current.Value, Is.EqualTo(85f).Within(0.001f));
                Assert.That(mana.Current.Value, Is.EqualTo(50f).Within(0.001f));
                Assert.That(interactable.IsSpent, Is.True);

                Assert.That(interactable.TryRestore(health, mana), Is.False);
                Assert.That(health.Current.Value, Is.EqualTo(85f).Within(0.001f));
                Assert.That(mana.Current.Value, Is.EqualTo(50f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TryHeal_StillHealsHealthOnly()
        {
            var bus = new SignalBus();
            var entity = new FakeEntity();
            var health = new HealthModel(entity, bus, 100f);
            entity.Health = health;
            health.TakeDamage(null, 40f, null);

            var go = new GameObject(nameof(TryHeal_StillHealsHealthOnly));
            try
            {
                go.AddComponent<BoxCollider>().isTrigger = true;
                var interactable = go.AddComponent<RestHealInteractable>();

                Assert.That(interactable.TryHeal(health), Is.True);
                Assert.That(health.Current.Value, Is.EqualTo(85f).Within(0.001f));
                Assert.That(interactable.IsSpent, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Interact_RestoresTheOverlappingPlayerOnce()
        {
            var objects = new List<GameObject>();
            try
            {
                var player = CreatePlayer(objects, Vector3.zero, out var health, out var mana, out var input);
                var rest = CreateRest(objects, "NearRest", Vector3.zero);
                Physics.SyncTransforms();
                PressInteract(input);

                Invoke(rest, "Update");
                Invoke(rest, "LateUpdate");

                Assert.That(health.Health.Current.Value, Is.EqualTo(85f).Within(0.001f));
                Assert.That(mana.Mana.Current.Value, Is.EqualTo(100f).Within(0.001f));
                Assert.That(rest.IsSpent, Is.True);
                Assert.That(player, Is.Not.Null);
            }
            finally
            {
                DestroyAll(objects);
            }
        }

        [Test]
        public void Interact_StillRestores_WhenAnotherLoadedRestRefreshesLater()
        {
            var objects = new List<GameObject>();
            try
            {
                CreatePlayer(objects, Vector3.zero, out var health, out var mana, out var input);
                var near = CreateRest(objects, "NearRest", Vector3.zero);
                var far = CreateRest(objects, "FarRest", new Vector3(40f, 0f, 0f));
                FillOverlap(objects, far.transform.position);
                Physics.SyncTransforms();
                PressInteract(input);

                Invoke(near, "Update");
                Invoke(far, "Update");
                Invoke(near, "LateUpdate");

                Assert.That(health.Health.Current.Value, Is.EqualTo(85f).Within(0.001f));
                Assert.That(mana.Mana.Current.Value, Is.EqualTo(100f).Within(0.001f));
                Assert.That(near.IsSpent, Is.True);
                Assert.That(far.IsSpent, Is.False);
            }
            finally
            {
                DestroyAll(objects);
            }
        }

        [Test]
        public void Interact_OutsideTheTrigger_DoesNotSpendTheRest()
        {
            var objects = new List<GameObject>();
            try
            {
                CreatePlayer(objects, new Vector3(30f, 0f, 0f), out var health, out var mana, out var input);
                var rest = CreateRest(objects, "NearRest", Vector3.zero);
                Physics.SyncTransforms();
                PressInteract(input);

                Invoke(rest, "Update");
                Invoke(rest, "LateUpdate");

                Assert.That(health.Health.Current.Value, Is.EqualTo(60f).Within(0.001f));
                Assert.That(mana.Mana.Current.Value, Is.EqualTo(40f).Within(0.001f));
                Assert.That(rest.IsSpent, Is.False);
            }
            finally
            {
                DestroyAll(objects);
            }
        }

        private static GameObject CreatePlayer(
            List<GameObject> objects,
            Vector3 position,
            out HealthBehaviour health,
            out ManaBehaviour mana,
            out PlayerCharacterInput input)
        {
            var player = new GameObject("RestPlayer");
            objects.Add(player);
            player.tag = "Player";
            player.transform.position = position;
            health = player.AddComponent<HealthBehaviour>();
            mana = player.AddComponent<ManaBehaviour>();
            var capsule = player.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.radius = 0.5f;
            capsule.center = new Vector3(0f, 1f, 0f);
            input = player.AddComponent<PlayerCharacterInput>();
            Invoke(health, "Awake");
            Invoke(mana, "Awake");
            health.Health.TakeDamage(null, 40f, null);
            mana.Mana.Spend(null, 60f);
            return player;
        }

        private static RestHealInteractable CreateRest(List<GameObject> objects, string name, Vector3 position)
        {
            var go = new GameObject(name);
            objects.Add(go);
            go.transform.position = position;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(4f, 4f, 4f);
            var interactable = go.AddComponent<RestHealInteractable>();
            Invoke(interactable, "Awake");
            return interactable;
        }

        private static void FillOverlap(List<GameObject> objects, Vector3 position)
        {
            for (var i = 0; i < 20; i++)
            {
                var filler = new GameObject("RestOverlapFiller" + i);
                objects.Add(filler);
                filler.transform.position = position;
                var box = filler.AddComponent<BoxCollider>();
                box.size = new Vector3(1f, 1f, 1f);
            }
        }

        private static void PressInteract(PlayerCharacterInput input)
        {
            var field = typeof(PlayerCharacterInput).GetField(
                "interactDown",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(input, true);
            input.Consume();
        }

        private static void DestroyAll(List<GameObject> objects)
        {
            for (var i = objects.Count - 1; i >= 0; i--)
            {
                if (objects[i] != null)
                {
                    Object.DestroyImmediate(objects[i]);
                }
            }
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, $"Missing method '{methodName}' on {target.GetType().Name}");
            method.Invoke(target, null);
        }
    }
}
