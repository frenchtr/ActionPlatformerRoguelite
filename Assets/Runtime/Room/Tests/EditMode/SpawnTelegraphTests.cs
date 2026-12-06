using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Room.Tests.EditMode
{
    public class SpawnTelegraphTests
    {
        [Test]
        public void MeasureCoverRadius_UsesBodyWidth_AndIgnoresInactiveMarkers()
        {
            var root = new GameObject("CoverRoot");
            var hidden = GameObject.CreatePrimitive(PrimitiveType.Cube);
            hidden.name = "HiddenSlash";
            hidden.transform.SetParent(root.transform, false);
            hidden.transform.localScale = new Vector3(8f, 8f, 8f);
            hidden.SetActive(false);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = new Vector3(1.2f, 1f, 1f);

            try
            {
                // Cube mesh half-extent is 0.5, so a 1.2 scale is 0.6 on X.
                Assert.That(SpawnTelegraphTiming.MeasureCoverRadius(root), Is.EqualTo(0.6f).Within(0.001f));
                Assert.That(SpawnTelegraphTiming.MeasureCoverRadius(null), Is.EqualTo(SpawnTelegraphTiming.MinimumCoverRadius));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void View_GrowsOpaquePillarThenFadesCircleAndPillarTogether()
        {
            var host = new GameObject("TelegraphViewHost");
            try
            {
                var view = host.AddComponent<SpawnTelegraphView>();
                const float cover = 0.8f;
                view.Begin(
                    new[] { new Vector3(1f, 0f, 0f), new Vector3(4f, 0f, 0f) },
                    cover,
                    SpawnTelegraphTiming.CircleDiameter,
                    SpawnTelegraphTiming.PillarHeight);

                Assert.That(CountNamed(host, "RuneCircle"), Is.EqualTo(2));
                Assert.That(CountNamed(host, "LightPillar"), Is.EqualTo(2));
                Assert.That(host.GetComponentsInChildren<Collider>(true), Is.Empty);
                AssertGrowth(view, host, 0f, cover);

                view.SetGrowth(0.5f);
                AssertGrowth(view, host, 0.5f, cover);

                view.SetGrowth(1f);
                AssertGrowth(view, host, 1f, cover);

                view.BeginFade(SpawnTelegraphTiming.FadeSeconds);
                Assert.That(view.IsFading, Is.True);
                Assert.That(view.PillarRadius, Is.EqualTo(cover).Within(0.001f));
                Assert.That(view.Opacity, Is.EqualTo(1f).Within(0.001f));

                view.Tick(SpawnTelegraphTiming.FadeSeconds * 0.5f);
                Assert.That(view.Opacity, Is.EqualTo(0.5f).Within(0.001f));
                Assert.That(ReadAlpha(host, "RuneCircle"), Is.EqualTo(0.5f).Within(0.001f));
                Assert.That(ReadAlpha(host, "LightPillar"), Is.EqualTo(0.5f).Within(0.001f));
                Assert.That(view.MarkerCount, Is.EqualTo(2));

                view.Tick(SpawnTelegraphTiming.FadeSeconds * 0.5f);
                Assert.That(view.MarkerCount, Is.EqualTo(0));
                Assert.That(CountNamed(host, "RuneCircle"), Is.EqualTo(0));
                Assert.That(CountNamed(host, "LightPillar"), Is.EqualTo(0));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Director_SpawnsWhenPillarCoversTheEnemy_ThenFades()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("TelegraphDirector");
            root.SetActive(false);
            cleanup.Add(root);

            var enemyTemplate = new GameObject("EnemyTemplate");
            enemyTemplate.SetActive(false);
            cleanup.Add(enemyTemplate);
            enemyTemplate.AddComponent<HealthBehaviour>();
            enemyTemplate.AddComponent<CharacterMovementController>();
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.SetParent(enemyTemplate.transform, false);
            body.transform.localScale = Vector3.one;

            var spawn0 = new GameObject("Spawn_0");
            spawn0.transform.SetParent(root.transform, false);
            spawn0.transform.position = new Vector3(0f, 0f, 0f);
            var spawn1 = new GameObject("Spawn_1");
            spawn1.transform.SetParent(root.transform, false);
            spawn1.transform.position = new Vector3(6f, 0f, 0f);

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(director, "enemyPrefab", enemyTemplate);
                SetPrivate(director, "spawnPoints", new[] { spawn0.transform, spawn1.transform });
                SetPrivate(director, "waves", new[] { new WaveDefinition { Count = 2, DelayBeforeSpawn = 0.5f } });

                var cover = SpawnTelegraphTiming.MeasureCoverRadius(enemyTemplate);
                director.BeginEncounter();
                Tick(director, 0f);

                Assert.That(director.AliveCount, Is.EqualTo(0));
                Assert.That(CountNamed(root, "RuneCircle"), Is.EqualTo(2));
                Assert.That(CountNamed(root, "LightPillar"), Is.EqualTo(2));
                Assert.That(FindSpawned(root.scene, "EnemyTemplate_W0_0"), Is.Null);
                var view = root.GetComponentInChildren<SpawnTelegraphView>(true);
                Assert.That(view, Is.Not.Null);
                AssertGrowth(view, root, 0f, cover);

                Tick(director, SpawnTelegraphTiming.WarningSeconds * 0.5f);
                Assert.That(director.AliveCount, Is.EqualTo(0));
                Assert.That(FindSpawned(root.scene, "EnemyTemplate_W0_0"), Is.Null);
                AssertGrowth(view, root, 0.5f, cover);

                Tick(director, SpawnTelegraphTiming.WarningSeconds * 0.5f);
                Assert.That(director.AliveCount, Is.EqualTo(2));
                Assert.That(view.PillarRadius, Is.EqualTo(cover).Within(0.001f));
                Assert.That(view.Opacity, Is.EqualTo(1f).Within(0.001f));
                var spawned = FindSpawned(root.scene, "EnemyTemplate_W0_0");
                Assert.That(spawned, Is.Not.Null);
                cleanup.Add(spawned);
                var spawned1 = FindSpawned(root.scene, "EnemyTemplate_W0_1");
                Assert.That(spawned1, Is.Not.Null);
                cleanup.Add(spawned1);

                Tick(director, SpawnTelegraphTiming.FadeSeconds);
                Assert.That(view.MarkerCount, Is.EqualTo(0));
                Assert.That(CountNamed(root, "RuneCircle"), Is.EqualTo(0));
            }
            finally
            {
                for (var i = 0; i < cleanup.Count; i++)
                {
                    if (cleanup[i] != null)
                    {
                        Object.DestroyImmediate(cleanup[i]);
                    }
                }
            }
        }

        [Test]
        public void Director_ZeroTelegraph_SpawnsWithoutMarkers()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("InstantDirector");
            root.SetActive(false);
            cleanup.Add(root);

            var enemyTemplate = new GameObject("InstantEnemy");
            enemyTemplate.SetActive(false);
            cleanup.Add(enemyTemplate);
            enemyTemplate.AddComponent<HealthBehaviour>();

            var spawn = new GameObject("Spawn");
            spawn.transform.SetParent(root.transform, false);

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(director, "telegraphSeconds", 0f);
                SetPrivate(director, "enemyPrefab", enemyTemplate);
                SetPrivate(director, "spawnPoints", new[] { spawn.transform });
                SetPrivate(director, "waves", new[] { new WaveDefinition { Count = 1, DelayBeforeSpawn = 1f } });

                director.BeginEncounter();
                Tick(director, 0f);

                Assert.That(director.AliveCount, Is.EqualTo(1));
                Assert.That(CountNamed(root, "RuneCircle"), Is.EqualTo(0));
                var spawned = FindSpawned(root.scene, "InstantEnemy_W0_0");
                if (spawned != null)
                {
                    cleanup.Add(spawned);
                }
            }
            finally
            {
                for (var i = 0; i < cleanup.Count; i++)
                {
                    if (cleanup[i] != null)
                    {
                        Object.DestroyImmediate(cleanup[i]);
                    }
                }
            }
        }

        private static void AssertGrowth(SpawnTelegraphView view, GameObject host, float progress, float cover)
        {
            Assert.That(view.Opacity, Is.EqualTo(1f).Within(0.001f));
            Assert.That(view.PillarRadius, Is.EqualTo(progress * cover).Within(0.001f));
            Assert.That(ReadAlpha(host, "RuneCircle"), Is.EqualTo(1f).Within(0.001f));
            Assert.That(ReadAlpha(host, "LightPillar"), Is.EqualTo(1f).Within(0.001f));
            var pillar = FindNamed(host, "LightPillar");
            Assert.That(pillar, Is.Not.Null);
            Assert.That(pillar.transform.localScale.x, Is.EqualTo(view.PillarRadius * 2f).Within(0.001f));
        }

        private static float ReadAlpha(GameObject host, string objectName)
        {
            var named = FindNamed(host, objectName);
            Assert.That(named, Is.Not.Null, objectName);
            var renderer = named.GetComponent<Renderer>();
            var block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            return block.GetColor("_BaseColor").a;
        }

        private static int CountNamed(GameObject host, string objectName)
        {
            var count = 0;
            var transforms = host.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == objectName)
                {
                    count++;
                }
            }

            return count;
        }

        private static GameObject FindNamed(GameObject host, string objectName)
        {
            var transforms = host.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == objectName)
                {
                    return transforms[i].gameObject;
                }
            }

            return null;
        }

        private static GameObject FindSpawned(UnityEngine.SceneManagement.Scene scene, string objectName)
        {
            var roots = scene.GetRootGameObjects();
            for (var i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == objectName)
                {
                    return roots[i];
                }
            }

            return null;
        }

        private static void Tick(RoomWaveDirector director, float deltaTime)
        {
            var method = typeof(RoomWaveDirector).GetMethod(
                "TickEncounter",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(director, new object[] { deltaTime });
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}'");
            field.SetValue(target, value);
        }
    }
}
