using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.AI
{
    public class SlamBarrageTimelineTests
    {
        [Test]
        public void OnlyZoneZeroTracks_AndTheBarrageIsOneCycle()
        {
            var enemy = new GameObject("Barrage");
            var player = new GameObject("Player");
            try
            {
                enemy.SetActive(false);
                var sensor = enemy.AddComponent<PlayerTargetSensor>();
                var arena = enemy.AddComponent<ArenaBoundsSensor>();
                var barrage = enemy.AddComponent<SlamBarrageBehaviour>();
                enemy.SetActive(true);

                SetPrivate(arena, "arenaMinX", -10f);
                SetPrivate(arena, "arenaMaxX", 10f);
                SetPrivate(arena, "arenaProbed", true);
                SetPrivate(barrage, "telegraphDuration", 1f);
                SetPrivate(barrage, "activeDuration", 0.2f);
                SetPrivate(barrage, "recoveryDuration", 0.2f);
                SetPrivate(barrage, "defaultZoneCount", 3);
                SetPrivate(barrage, "usePhaseZoneCount", false);

                player.transform.position = new Vector3(2f, 0f, 0f);
                sensor.SetPlayerTarget(player.transform);
                var body = enemy.transform.position;

                Assert.That(barrage.Begin(), Is.True);
                Assert.That(barrage.ZoneCount, Is.EqualTo(3));
                Assert.That(barrage.ZoneX(0), Is.EqualTo(2f).Within(0.0001f));
                var zoneOne = barrage.ZoneX(1);
                var zoneTwo = barrage.ZoneX(2);

                player.transform.position = new Vector3(6f, 0f, 0f);
                barrage.Tick(0.4f);
                Assert.That(barrage.Phase, Is.EqualTo(AttackExecutionPhase.Telegraph));
                Assert.That(barrage.ZoneX(0), Is.EqualTo(6f).Within(0.0001f));
                Assert.That(barrage.ZoneX(1), Is.EqualTo(zoneOne).Within(0.0001f));
                Assert.That(barrage.ZoneX(2), Is.EqualTo(zoneTwo).Within(0.0001f));
                Assert.That(barrage.IsRunning, Is.True);

                barrage.Tick(0.6f);
                barrage.Tick(0.2f);
                barrage.Tick(0.2f);
                Assert.That(barrage.Phase, Is.EqualTo(AttackExecutionPhase.Idle));
                Assert.That(barrage.IsRunning, Is.False);
                Assert.That(enemy.transform.position, Is.EqualTo(body));
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void BossPhaseTransitionVerb_IsStillSlamBarrage()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Encounters/Boss/Boss.prefab");
            Assert.That(prefab, Is.Not.Null);
            var config = prefab.GetComponent<AIEntityInstanceConfig>();
            Assert.That(config.PhaseTransitionVerb, Is.TypeOf<SlamBarrageBehaviour>());
        }

        [Test]
        public void ElitePhaseTransitionVerb_IsStillLeapSlam()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Content/Encounters/Elite/Elite.prefab");
            Assert.That(prefab, Is.Not.Null);
            var config = prefab.GetComponent<AIEntityInstanceConfig>();
            Assert.That(config.PhaseTransitionVerb, Is.TypeOf<LeapSlamBehaviour>());
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var type = target.GetType();
            FieldInfo field = null;
            while (type != null && field == null)
            {
                field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                type = type.BaseType;
            }

            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
