using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class RoomEnemyContainmentTests
    {
        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void HasEscaped_KeepsPointsInsideTheMargin_OnEveryAxis()
        {
            var room = new Bounds(new Vector3(10f, 2f, 0f), new Vector3(20f, 8f, 4f));
            var margin = RoomEnemyContainment.EscapeMargin;

            Assert.That(RoomEnemyContainment.HasEscaped(room, room.center), Is.False);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.max + new Vector3(margin, 0f, 0f)), Is.False);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.min - new Vector3(margin, 0f, 0f)), Is.False);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.max + new Vector3(0f, margin, 0f)), Is.False);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.min - new Vector3(0f, margin, 0f)), Is.False);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.max + new Vector3(0f, 0f, margin)), Is.False);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.min - new Vector3(0f, 0f, margin)), Is.False);
        }

        [Test]
        public void HasEscaped_FlagsPointsPastTheMargin_OnEveryAxis()
        {
            var room = new Bounds(new Vector3(10f, 2f, 0f), new Vector3(20f, 8f, 4f));
            var past = RoomEnemyContainment.EscapeMargin + 0.05f;

            Assert.That(RoomEnemyContainment.HasEscaped(room, room.max + new Vector3(past, 0f, 0f)), Is.True);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.min - new Vector3(past, 0f, 0f)), Is.True);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.max + new Vector3(0f, past, 0f)), Is.True);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.min - new Vector3(0f, past, 0f)), Is.True);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.max + new Vector3(0f, 0f, past)), Is.True);
            Assert.That(RoomEnemyContainment.HasEscaped(room, room.min - new Vector3(0f, 0f, past)), Is.True);
        }

        [Test]
        public void Sweep_KillsEnemyDeath_OutsideSolidBounds()
        {
            var module = CreateModule(Vector3.zero, new Vector3(10f, 4f, 2f));
            Assert.That(LevelModuleSolidBounds.TryGet(module, out var bounds), Is.True);
            var outside = bounds.center + new Vector3(bounds.extents.x + RoomEnemyContainment.EscapeMargin + 2f, 0f, 0f);
            var enemy = CreateCombatant("Escaped", outside, withEnemyDeath: true);
            try
            {
                RoomEnemyContainment.Sweep(null);
                Assert.That(enemy.Health, Is.Not.Null);
                Assert.That(enemy.Health.IsDead, Is.True);
            }
            finally
            {
                Destroy(enemy, module);
            }
        }

        [Test]
        public void Sweep_LeavesEnemyDeath_InsideSolidBounds()
        {
            var module = CreateModule(Vector3.zero, new Vector3(10f, 4f, 2f));
            Assert.That(LevelModuleSolidBounds.TryGet(module, out var bounds), Is.True);
            var enemy = CreateCombatant("Inside", bounds.center, withEnemyDeath: true);
            try
            {
                RoomEnemyContainment.Sweep(null);
                Assert.That(enemy.Health, Is.Not.Null);
                Assert.That(enemy.Health.IsDead, Is.False);
                Assert.That(enemy.Health.Current.Value, Is.EqualTo(enemy.Health.Maximum.Value));
            }
            finally
            {
                Destroy(enemy, module);
            }
        }

        [Test]
        public void Sweep_IgnoresActorsWithoutEnemyDeath()
        {
            var module = CreateModule(Vector3.zero, new Vector3(10f, 4f, 2f));
            Assert.That(LevelModuleSolidBounds.TryGet(module, out var bounds), Is.True);
            var outside = bounds.center + new Vector3(bounds.extents.x + RoomEnemyContainment.EscapeMargin + 2f, 0f, 0f);
            var actor = CreateCombatant("Prop", outside, withEnemyDeath: false);
            try
            {
                RoomEnemyContainment.Sweep(null);
                Assert.That(actor.Health, Is.Not.Null);
                Assert.That(actor.Health.IsDead, Is.False);
            }
            finally
            {
                Destroy(actor, module);
            }
        }

        [Test]
        public void Sweep_IgnoresParkedModules()
        {
            var parked = new Vector3(0f, LevelModuleSolidBounds.ParkedModuleCutoffY - 5f, 0f);
            var module = CreateModule(parked, new Vector3(10f, 4f, 2f));
            var enemy = CreateCombatant("Stray", Vector3.zero, withEnemyDeath: true);
            try
            {
                Assert.That(LevelModuleSolidBounds.IsParked(module), Is.True);
                RoomEnemyContainment.Sweep(null);
                Assert.That(enemy.Health, Is.Not.Null);
                Assert.That(enemy.Health.IsDead, Is.False);
            }
            finally
            {
                Destroy(enemy, module);
            }
        }

        private static LevelModule CreateModule(Vector3 position, Vector3 size)
        {
            var moduleObject = new GameObject("Module");
            moduleObject.transform.position = position;
            var module = moduleObject.AddComponent<LevelModule>();
            var box = moduleObject.AddComponent<BoxCollider>();
            box.size = size;
            return module;
        }

        private static HealthBehaviour CreateCombatant(string name, Vector3 position, bool withEnemyDeath)
        {
            var combatant = new GameObject(name);
            combatant.transform.position = position;
            if (withEnemyDeath)
            {
                combatant.AddComponent<EnemyDeath>();
            }

            var health = combatant.GetComponent<HealthBehaviour>();
            if (health == null)
            {
                health = combatant.AddComponent<HealthBehaviour>();
            }

            // Edit Mode does not send Awake, which is where HealthBehaviour builds Health.
            var awake = typeof(HealthBehaviour).GetMethod(
                "Awake",
                BindingFlags.Instance | BindingFlags.NonPublic);
            awake.Invoke(health, null);
            return health;
        }

        private static void Destroy(HealthBehaviour combatant, LevelModule module)
        {
            if (combatant != null)
            {
                Object.DestroyImmediate(combatant.gameObject);
            }

            if (module != null)
            {
                Object.DestroyImmediate(module.gameObject);
            }
        }
    }
}
