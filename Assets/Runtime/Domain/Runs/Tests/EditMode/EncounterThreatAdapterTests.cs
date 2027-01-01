using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public sealed class EncounterThreatAdapterTests
    {
        [TestCase(RoomType.Horde, 100f, 50f, true, true)]
        [TestCase(RoomType.Elite, 100f, 50f, true, true)]
        [TestCase(RoomType.Boss, 2700f, 640f, false, false)]
        public void StampAndSpawn_ApplyTheRoomMultipliers_AndHitReadsDamage(
            RoomType roomType,
            float residentAuthoredHealth,
            float spawnedAuthoredHealth,
            bool residentScalesHealth,
            bool spawnedScalesHealth)
        {
            var facts = new EncounterThreatFacts
            {
                RoomType = roomType,
                CombatOrdinal = 5,
                ExpectedCombatRooms = 10,
                EndlessActive = true,
                EncounterRoomsReached = 4,
                CombatRoomsBefore = 0,
                HasPlayerLevel = false,
                Recipe = EncounterThreatRecipe.Default,
            };
            var multipliers = EncounterThreat.Default.MultipliersFor(facts);

            var module = new GameObject("ThreatModule");
            try
            {
                module.AddComponent<LevelModule>();
                var resident = CreateEnemy(
                    "Resident",
                    module.transform,
                    residentAuthoredHealth,
                    residentScalesHealth);

                var holder = EncounterThreatAdapter.Stamp(module, multipliers);
                Assert.That(holder, Is.Not.Null);
                Assert.That(holder.HealthMultiplier, Is.EqualTo(multipliers.Health).Within(0.0001f));
                Assert.That(holder.DamageMultiplier, Is.EqualTo(multipliers.Damage).Within(0.0001f));

                Assert.That(
                    resident.Health.Current.Value,
                    Is.EqualTo(residentScalesHealth
                        ? residentAuthoredHealth * multipliers.Health
                        : residentAuthoredHealth).Within(0.0001f));
                Assert.That(
                    EncounterThreatAdapter.Of(resident),
                    Is.EqualTo(multipliers.Damage).Within(0.0001f));

                var spawned = CreateEnemy(
                    "Spawned",
                    null,
                    spawnedAuthoredHealth,
                    spawnedScalesHealth);
                EncounterThreatAdapter.ApplySpawn(spawned.gameObject, holder);

                Assert.That(
                    spawned.Health.Current.Value,
                    Is.EqualTo(spawnedScalesHealth
                        ? spawnedAuthoredHealth * multipliers.Health
                        : spawnedAuthoredHealth).Within(0.0001f));
                Assert.That(
                    EncounterThreatAdapter.Of(spawned),
                    Is.EqualTo(multipliers.Damage).Within(0.0001f));

                Object.DestroyImmediate(spawned.gameObject);
            }
            finally
            {
                Object.DestroyImmediate(module);
            }
        }

        [Test]
        public void Spawn_WithoutAModuleStamp_LeavesAuthoredStats()
        {
            var enemy = CreateEnemy("Unscaled", null, 100f, true);
            try
            {
                EncounterThreatAdapter.ApplySpawn(enemy.gameObject, null);

                Assert.That(enemy.Health.Maximum.Value, Is.EqualTo(100f).Within(0.0001f));
                Assert.That(EncounterThreatAdapter.Of(enemy), Is.EqualTo(1f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(enemy.gameObject);
            }
        }

        [Test]
        public void Of_WithoutAnAdapter_ReturnsOne()
        {
            var plain = new GameObject("Plain");
            try
            {
                Assert.That(EncounterThreatAdapter.Of(plain.transform), Is.EqualTo(1f).Within(0.0001f));
                Assert.That(EncounterThreatAdapter.Of((Component)null), Is.EqualTo(1f).Within(0.0001f));
            }
            finally
            {
                Object.DestroyImmediate(plain);
            }
        }

        private static HealthBehaviour CreateEnemy(
            string name,
            Transform parent,
            float authoredHealth,
            bool scaleHealth)
        {
            var go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }

            var health = go.AddComponent<HealthBehaviour>();
            SetPrivate(health, "baseMaximum", authoredHealth);
            Invoke(health, "Awake");
            var adapter = go.AddComponent<EncounterThreatAdapter>();
            adapter.SetScaleHealth(scaleHealth);
            return health;
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }
}
