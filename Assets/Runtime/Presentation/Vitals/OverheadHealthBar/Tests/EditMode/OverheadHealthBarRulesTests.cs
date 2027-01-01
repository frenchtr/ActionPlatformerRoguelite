using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.OverheadHealthBar;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class OverheadHealthBarRulesTests
    {
        [Test]
        public void ShouldShow_LivingEnemy_IsTrue()
        {
            var enemy = CreateHealth("Enemy");
            InvokeAwake(enemy);

            Assert.That(OverheadHealthBarRules.ShouldShow(enemy, null), Is.True);

            Object.DestroyImmediate(enemy.gameObject);
        }

        [Test]
        public void ShouldShow_Player_IsFalse()
        {
            var player = CreateHealth("Player");
            InvokeAwake(player);

            Assert.That(OverheadHealthBarRules.ShouldShow(player, player.transform), Is.False);

            Object.DestroyImmediate(player.gameObject);
        }

        [Test]
        public void ShouldShow_Boss_IsFalse()
        {
            var go = new GameObject("Boss");
            go.SetActive(false);
            var boss = go.AddComponent<HealthBehaviour>();
            go.AddComponent<BossEncounterActivator>();
            InvokeAwake(boss);

            Assert.That(OverheadHealthBarRules.ShouldShow(boss, null), Is.False);

            Object.DestroyImmediate(go);
        }

        [Test]
        public void ShouldShow_DeadEnemy_IsFalse()
        {
            var enemy = CreateHealth("Enemy");
            InvokeAwake(enemy);
            enemy.Health.TakeDamage(null, 999f, null);

            Assert.That(OverheadHealthBarRules.ShouldShow(enemy, null), Is.False);

            Object.DestroyImmediate(enemy.gameObject);
        }

        [Test]
        public void HeadWorldPosition_Capsule_UsesTopOfCapsule()
        {
            var go = new GameObject("Dummy");
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.height = 2f;
            capsule.center = new Vector3(0f, 1f, 0f);

            var head = OverheadHealthBarRules.HeadWorldPosition(go.transform);

            Assert.That(head.y, Is.EqualTo(2f).Within(0.0001f));
            Object.DestroyImmediate(go);
        }

        [Test]
        public void IsOnScreen_InsideViewport_IsTrue()
        {
            Assert.That(OverheadHealthBarRules.IsOnScreen(new Vector3(10f, 20f, 1f), 100f, 80f), Is.True);
        }

        [Test]
        public void IsOnScreen_OutsideViewport_IsFalse()
        {
            Assert.That(OverheadHealthBarRules.IsOnScreen(new Vector3(-1f, 20f, 1f), 100f, 80f), Is.False);
        }

        private static HealthBehaviour CreateHealth(string name)
        {
            var go = new GameObject(name);
            return go.AddComponent<HealthBehaviour>();
        }

        private static void InvokeAwake(HealthBehaviour health)
        {
            var awake = typeof(HealthBehaviour).GetMethod(
                "Awake",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            awake.Invoke(health, null);
        }
    }
}
