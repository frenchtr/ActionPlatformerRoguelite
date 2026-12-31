using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class SpawnTelegraphTests
    {
        private readonly List<Object> plans = new();

        [TearDown]
        public void DestroyPlans()
        {
            for (var i = 0; i < this.plans.Count; i++)
            {
                if (this.plans[i] != null)
                {
                    Object.DestroyImmediate(this.plans[i]);
                }
            }

            this.plans.Clear();
            HordeBudgetPace.Reset();
        }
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

                var elite = new GameObject("EliteCapsule");
                var capsule = elite.AddComponent<CapsuleCollider>();
                capsule.radius = 0.7425f;
                capsule.height = 2.97f;
                capsule.direction = 1;
                Assert.That(SpawnTelegraphTiming.MeasureCoverRadius(elite), Is.EqualTo(0.7425f).Within(0.001f));
                Object.DestroyImmediate(elite);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void View_SizesEachMarkerToItsOwnBody()
        {
            var host = new GameObject("SizedTelegraph");
            try
            {
                var view = host.AddComponent<SpawnTelegraphView>();
                const float elite = 0.7425f;
                const float escort = 0.35f;
                view.Begin(
                    new[] { Vector3.zero, new Vector3(4f, 0f, 0f) },
                    elite,
                    SpawnTelegraphTiming.CircleDiameter,
                    SpawnTelegraphTiming.PillarHeight,
                    coverRadii: new[] { elite, escort });

                var circles = Circles(host);
                Assert.That(circles, Has.Count.EqualTo(2));
                Assert.That(circles[0].localScale.x, Is.EqualTo(DiscDiameter(elite)).Within(0.001f));
                Assert.That(circles[1].localScale.x, Is.EqualTo(DiscDiameter(escort)).Within(0.001f));
                Assert.That(circles[0].localScale.x, Is.GreaterThan(circles[1].localScale.x));

                view.SetGrowth(1f);
                Assert.That(view.PillarRadiusAt(0), Is.EqualTo(elite).Within(0.001f));
                Assert.That(view.PillarRadiusAt(1), Is.EqualTo(escort).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(host);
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
                AssertGroundDisc(host, cover);
                AssertPillarReachesOffScreen(host);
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
        public void View_StaggersPillarGrowth_AndReportsEachMarkerWhenItCovers()
        {
            var host = new GameObject("StaggeredTelegraph");
            try
            {
                var view = host.AddComponent<SpawnTelegraphView>();
                const float cover = 0.5f;
                view.Begin(
                    new[] { new Vector3(0f, 0f, 0f), new Vector3(3f, 0f, 0f) },
                    cover,
                    SpawnTelegraphTiming.CircleDiameter,
                    SpawnTelegraphTiming.PillarHeight,
                    SpawnTelegraphTiming.WarningSeconds,
                    SpawnTelegraphTiming.StaggerSeconds);

                view.Advance(SpawnTelegraphTiming.WarningSeconds * 0.5f);
                Assert.That(view.PillarRadiusAt(0), Is.EqualTo(cover * 0.5f).Within(0.001f));
                Assert.That(view.PillarRadiusAt(1), Is.LessThan(view.PillarRadiusAt(0)));
                Assert.That(view.CollectReady(), Is.Empty);

                view.Advance(SpawnTelegraphTiming.WarningSeconds * 0.5f);
                var first = view.CollectReady();
                Assert.That(first.Count, Is.EqualTo(1));
                Assert.That(first[0], Is.EqualTo(0));
                Assert.That(view.PillarRadiusAt(1), Is.LessThan(cover));

                view.Advance(SpawnTelegraphTiming.StaggerSeconds);
                var second = view.CollectReady();
                Assert.That(second.Count, Is.EqualTo(1));
                Assert.That(second[0], Is.EqualTo(1));
                Assert.That(view.PillarRadiusAt(1), Is.EqualTo(cover).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void View_DropsTheMarkerWhenItsEnemyDies_AndLeavesTheOther()
        {
            var host = new GameObject("DeadCombatantTelegraph");
            var living = new GameObject("Living");
            var dead = new GameObject("Dead");
            try
            {
                var livingHealth = living.AddComponent<HealthBehaviour>();
                var deadHealth = dead.AddComponent<HealthBehaviour>();
                Invoke(livingHealth, "Awake");
                Invoke(deadHealth, "Awake");
                var view = host.AddComponent<SpawnTelegraphView>();
                const float cover = 0.5f;
                view.Begin(
                    new[] { Vector3.zero, new Vector3(4f, 0f, 0f) },
                    cover,
                    SpawnTelegraphTiming.CircleDiameter,
                    SpawnTelegraphTiming.PillarHeight);
                view.SetGrowth(1f);
                view.BeginFade(0, SpawnTelegraphTiming.FadeSeconds, deferTick: true);
                view.BeginFade(1, SpawnTelegraphTiming.FadeSeconds, deferTick: true);
                view.BindCombatant(0, dead);
                view.BindCombatant(1, living);

                deadHealth.Health.TakeDamage(null, deadHealth.Health.Maximum.Value, null);
                view.DismissDeadCombatants();

                Assert.That(view.MarkerCount, Is.EqualTo(1));
                Assert.That(view.PillarRadiusAt(0), Is.EqualTo(0f).Within(0.001f));
                Assert.That(view.PillarRadiusAt(1), Is.EqualTo(cover).Within(0.001f));
                Assert.That(CountNamed(host, "LightPillar"), Is.EqualTo(1));
                Assert.That(livingHealth.Health.Current.Value, Is.GreaterThan(0f));
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(living);
                Object.DestroyImmediate(dead);
            }
        }

        [Test]
        public void Director_OpeningWaveIsInstant_LaterWaveStaggersSpawnAndFade()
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
            var spawn2 = new GameObject("Spawn_2");
            spawn2.transform.SetParent(root.transform, false);
            spawn2.transform.position = new Vector3(12f, 0f, 0f);
            var spawn3 = new GameObject("Spawn_3");
            spawn3.transform.SetParent(root.transform, false);
            spawn3.transform.position = new Vector3(18f, 0f, 0f);

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(
                    director,
                    "spawnPoints",
                    new[] { spawn0.transform, spawn1.transform, spawn2.transform, spawn3.transform });
                UseSlash(director, enemyTemplate, 3);

                var cover = SpawnTelegraphTiming.MeasureCoverRadius(enemyTemplate);
                director.BeginEncounter();
                Tick(director, 0f);

                Assert.That(director.AliveCount, Is.EqualTo(1));
                Assert.That(CountNamed(root, "RuneCircle"), Is.EqualTo(0));
                Assert.That(CountNamed(root, "LightPillar"), Is.EqualTo(0));
                var opening = FindSpawned(root.scene, "EnemyTemplate_W0_0");
                Assert.That(opening, Is.Not.Null);
                cleanup.Add(opening);

                StateOf(director).NotifyEnemyDied();
                Tick(director, 0f);

                Assert.That(director.AliveCount, Is.EqualTo(0));
                Assert.That(CountNamed(root, "RuneCircle"), Is.EqualTo(2));
                Assert.That(CountNamed(root, "LightPillar"), Is.EqualTo(2));
                Assert.That(FindSpawned(root.scene, "EnemyTemplate_W1_0"), Is.Null);
                var view = root.GetComponentInChildren<SpawnTelegraphView>(true);
                Assert.That(view, Is.Not.Null);
                AssertGroundDisc(root, cover);
                AssertPillarReachesOffScreen(root);
                Assert.That(view.PillarRadiusAt(0), Is.EqualTo(0f).Within(0.001f));

                Tick(director, SpawnTelegraphTiming.WarningSeconds * 0.5f);
                Assert.That(director.AliveCount, Is.EqualTo(0));
                Assert.That(view.PillarRadiusAt(0), Is.EqualTo(cover * 0.5f).Within(0.001f));
                Assert.That(view.PillarRadiusAt(1), Is.LessThan(view.PillarRadiusAt(0)));
                Assert.That(FindSpawned(root.scene, "EnemyTemplate_W1_0"), Is.Null);

                Tick(director, SpawnTelegraphTiming.WarningSeconds * 0.5f);
                Assert.That(director.AliveCount, Is.EqualTo(2));
                Assert.That(view.PillarRadiusAt(0), Is.EqualTo(cover).Within(0.001f));
                Assert.That(view.OpacityAt(0), Is.EqualTo(1f).Within(0.001f));
                var first = FindSpawned(root.scene, "EnemyTemplate_W1_0");
                Assert.That(first, Is.Not.Null);
                cleanup.Add(first);
                Assert.That(FindSpawned(root.scene, "EnemyTemplate_W1_1"), Is.Null);

                StateOf(director).NotifyEnemyDied();
                Assert.That(director.AliveCount, Is.EqualTo(1));
                Assert.That(StateOf(director).WaveIndex, Is.EqualTo(1));

                Tick(director, SpawnTelegraphTiming.StaggerSeconds);
                var second = FindSpawned(root.scene, "EnemyTemplate_W1_1");
                Assert.That(second, Is.Not.Null);
                cleanup.Add(second);
                Assert.That(director.AliveCount, Is.EqualTo(1));
                Assert.That(view.PillarRadiusAt(1), Is.EqualTo(cover).Within(0.001f));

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
        public void Director_OversizedWave_TelegraphsOnlyThePointsItWillUse()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("PartialTelegraph");
            root.SetActive(false);
            cleanup.Add(root);

            var enemyTemplate = new GameObject("EnemyTemplate");
            enemyTemplate.SetActive(false);
            cleanup.Add(enemyTemplate);
            enemyTemplate.AddComponent<HealthBehaviour>();

            const int pointCount = 10;
            var points = new Transform[pointCount];
            for (var i = 0; i < pointCount; i++)
            {
                var spawn = new GameObject($"Spawn_{i}");
                spawn.transform.SetParent(root.transform, false);
                spawn.transform.position = new Vector3(i * 3f, 0f, 0f);
                points[i] = spawn.transform;
            }

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(director, "spawnPoints", points);
                UseSlash(director, enemyTemplate, 12);
                RaisePaceCap(12);

                director.BeginEncounter();
                Tick(director, 0f);
                Assert.That(director.AliveCount, Is.EqualTo(4));
                for (var i = 0; i < 4; i++)
                {
                    var opening = FindSpawned(root.scene, $"EnemyTemplate_W0_{i}");
                    Assert.That(opening, Is.Not.Null, $"EnemyTemplate_W0_{i}");
                    cleanup.Add(opening);
                    StateOf(director).NotifyEnemyDied();
                }

                Assert.That(CountNamed(root, "LightPillar"), Is.EqualTo(0));
                Tick(director, 0f);

                var expected = WaveSpawnLayout.ResolveCount(pointCount, pointCount);
                Assert.That(expected, Is.EqualTo(6));
                Assert.That(director.AliveCount, Is.EqualTo(0));
                Assert.That(CountNamed(root, "RuneCircle"), Is.EqualTo(expected));
                Assert.That(CountNamed(root, "LightPillar"), Is.EqualTo(expected));
                Assert.That(FindSpawned(root.scene, "EnemyTemplate_W1_0"), Is.Null);

                var release = SpawnTelegraphTiming.WarningSeconds
                    + (SpawnTelegraphTiming.StaggerSeconds * (expected - 1))
                    + 0.05f;
                Tick(director, release);

                Assert.That(director.AliveCount, Is.EqualTo(expected));
                for (var i = 0; i < pointCount; i++)
                {
                    var spawned = FindSpawned(root.scene, $"EnemyTemplate_W1_{i}");
                    if (i < expected)
                    {
                        Assert.That(spawned, Is.Not.Null, $"EnemyTemplate_W1_{i}");
                        cleanup.Add(spawned);
                    }
                    else
                    {
                        Assert.That(spawned, Is.Null, $"EnemyTemplate_W1_{i}");
                    }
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

        [Test]
        public void Director_KillingASpawnedEnemy_RemovesItsTelegraphBeforeTheFadeFinishes()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("KilledDuringTelegraph");
            root.SetActive(false);
            cleanup.Add(root);

            var bus = ScriptableObject.CreateInstance<ScriptableSignalBus>();
            this.plans.Add(bus);

            var enemyTemplate = new GameObject("EnemyTemplate");
            enemyTemplate.SetActive(false);
            cleanup.Add(enemyTemplate);
            var templateHealth = enemyTemplate.AddComponent<HealthBehaviour>();
            SetPrivate(templateHealth, "signalBus", bus);

            var spawn0 = new GameObject("Spawn_0");
            spawn0.transform.SetParent(root.transform, false);
            var spawn1 = new GameObject("Spawn_1");
            spawn1.transform.SetParent(root.transform, false);
            spawn1.transform.position = new Vector3(6f, 0f, 0f);
            var spawn2 = new GameObject("Spawn_2");
            spawn2.transform.SetParent(root.transform, false);
            spawn2.transform.position = new Vector3(12f, 0f, 0f);
            var spawn3 = new GameObject("Spawn_3");
            spawn3.transform.SetParent(root.transform, false);
            spawn3.transform.position = new Vector3(18f, 0f, 0f);

            try
            {
                var director = root.AddComponent<RoomWaveDirector>();
                SetPrivate(director, "startOnEnable", false);
                SetPrivate(director, "beginOnRoomEnter", false);
                SetPrivate(director, "signalBus", bus);
                SetPrivate(
                    director,
                    "spawnPoints",
                    new[] { spawn0.transform, spawn1.transform, spawn2.transform, spawn3.transform });
                UseSlash(director, enemyTemplate, 3);
                Invoke(director, "Awake");
                Invoke(director, "OnEnable");

                director.BeginEncounter();
                Tick(director, 0f);
                var opening = FindSpawned(root.scene, "EnemyTemplate_W0_0");
                Assert.That(opening, Is.Not.Null);
                cleanup.Add(opening);
                StateOf(director).NotifyEnemyDied();
                Tick(director, 0f);
                Assert.That(CountNamed(root, "LightPillar"), Is.EqualTo(2));

                Tick(director, SpawnTelegraphTiming.WarningSeconds);
                var first = FindSpawned(root.scene, "EnemyTemplate_W1_0");
                Assert.That(first, Is.Not.Null);
                cleanup.Add(first);
                Assert.That(FindSpawned(root.scene, "EnemyTemplate_W1_1"), Is.Null);

                Kill(first);
                Assert.That(director.AliveCount, Is.EqualTo(1));
                Assert.That(director.IsCleared, Is.False);
                Assert.That(CountNamed(root, "LightPillar"), Is.EqualTo(1));
                var view = root.GetComponentInChildren<SpawnTelegraphView>(true);
                Assert.That(view.MarkerCount, Is.EqualTo(1));
                Assert.That(view.PillarRadiusAt(0), Is.EqualTo(0f).Within(0.001f));
                Assert.That(view.PillarRadiusAt(1), Is.GreaterThan(0f));

                Tick(director, SpawnTelegraphTiming.StaggerSeconds);
                var second = FindSpawned(root.scene, "EnemyTemplate_W1_1");
                Assert.That(second, Is.Not.Null);
                cleanup.Add(second);

                Kill(second);
                Assert.That(director.IsCleared, Is.True);
                Assert.That(CountNamed(root, "LightPillar"), Is.EqualTo(0));
                Assert.That(CountNamed(root, "RuneCircle"), Is.EqualTo(0));

                Invoke(director, "Update");
                Assert.That(CountNamed(root, "LightPillar"), Is.EqualTo(0));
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
                SetPrivate(director, "spawnPoints", new[] { spawn.transform });
                UseSlash(director, enemyTemplate, 1);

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

        private static void AssertGroundDisc(GameObject host, float cover)
        {
            var circle = FindNamed(host, "RuneCircle");
            Assert.That(circle, Is.Not.Null);
            Assert.That(Quaternion.Angle(circle.transform.localRotation, Quaternion.identity), Is.LessThan(0.01f));
            Assert.That(circle.transform.localScale.y, Is.LessThan(0.2f));
            Assert.That(circle.transform.localScale.x, Is.GreaterThanOrEqualTo(cover * 2f));
            Assert.That(circle.transform.localScale.z, Is.EqualTo(circle.transform.localScale.x).Within(0.001f));
            Assert.That(
                circle.transform.localPosition.y,
                Is.EqualTo(SpawnTelegraphTiming.CircleGroundLift).Within(0.001f));
        }

        private static void AssertPillarReachesOffScreen(GameObject host)
        {
            var pillar = FindNamed(host, "LightPillar");
            Assert.That(pillar, Is.Not.Null);
            var top = pillar.transform.localPosition.y + pillar.transform.localScale.y;
            Assert.That(top, Is.EqualTo(SpawnTelegraphTiming.PillarHeight).Within(0.001f));
            Assert.That(top, Is.GreaterThan(13f));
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

        private static float DiscDiameter(float cover)
        {
            return Mathf.Max(SpawnTelegraphTiming.CircleDiameter, (cover * 2f) + 0.4f);
        }

        private static List<Transform> Circles(GameObject host)
        {
            var circles = new List<Transform>();
            var transforms = host.GetComponentsInChildren<Transform>(true);
            for (var i = 0; i < transforms.Length; i++)
            {
                if (transforms[i].name == "RuneCircle")
                {
                    circles.Add(transforms[i]);
                }
            }

            return circles;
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

        private static WaveEncounterState StateOf(RoomWaveDirector director)
        {
            var field = typeof(RoomWaveDirector).GetField("state", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            return (WaveEncounterState)field.GetValue(director);
        }

        private static void Kill(GameObject enemy)
        {
            enemy.SetActive(true);
            var health = enemy.GetComponent<HealthBehaviour>();
            Assert.That(health, Is.Not.Null);
            if (health.Health == null)
            {
                Invoke(health, "Awake");
            }

            Assert.That(health.Health, Is.Not.Null);
            health.Health.TakeDamage(null, health.Health.Maximum.Value, null);
        }

        private static void Tick(RoomWaveDirector director, float deltaTime)
        {
            var method = typeof(RoomWaveDirector).GetMethod(
                "TickEncounter",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(director, new object[] { deltaTime });
        }

        private static void RaisePaceCap(int minimum)
        {
            HordeBudgetPace.Reset();
            var guard = 0;
            while (HordeBudgetPace.Cap < minimum && guard < 8)
            {
                var before = HordeBudgetPace.Cap;
                HordeBudgetPace.BeginSample(before, 0f);
                Assert.That(HordeBudgetPace.TryCompleteSample(0f), Is.True);
                Assert.That(HordeBudgetPace.Cap, Is.GreaterThan(before));
                guard++;
            }

            Assert.That(HordeBudgetPace.Cap, Is.GreaterThanOrEqualTo(minimum));
        }

        private void UseSlash(RoomWaveDirector director, GameObject prefab, int maximumBudget)
        {
            var table = ScriptableObject.CreateInstance<SpawnTable>();
            SetPrivate(
                table,
                "entries",
                new[] { new SpawnTableEntry { Prefab = prefab, Cost = 1, Priority = 1 } });
            var formation = ScriptableObject.CreateInstance<Formation>();
            SetPrivate(
                formation,
                "members",
                new[] { new FormationMember { Prefab = prefab, Ratio = 1 } });
            SetPrivate(director, "spawnTable", table);
            SetPrivate(director, "formations", new[] { formation });
            SetPrivate(director, "maximumBudget", maximumBudget);
            this.plans.Add(table);
            this.plans.Add(formation);
        }

        private static void Invoke(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"Missing field '{fieldName}'");
            field.SetValue(target, value);
        }
    }
}
