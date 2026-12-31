using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite.Tests.EditMode
{
    public class EliteSpawnTelegraphTests
    {
        private readonly List<Object> owned = new();

        [TearDown]
        public void DestroyOwned()
        {
            for (var i = 0; i < this.owned.Count; i++)
            {
                if (this.owned[i] != null)
                {
                    Object.DestroyImmediate(this.owned[i]);
                }
            }

            this.owned.Clear();
        }

        [Test]
        public void LaterWave_OpensAPortalSizedToTheElite()
        {
            var cleanup = new List<GameObject>();
            var root = new GameObject("EliteTelegraph");
            root.SetActive(false);
            cleanup.Add(root);

            var elite = new GameObject("EliteBody");
            elite.SetActive(false);
            cleanup.Add(elite);
            elite.AddComponent<HealthBehaviour>();
            var capsule = elite.AddComponent<CapsuleCollider>();
            capsule.radius = 0.7425f;
            capsule.height = 2.97f;
            capsule.direction = 1;

            var escort = GameObject.CreatePrimitive(PrimitiveType.Cube);
            escort.name = "Escort";
            escort.SetActive(false);
            cleanup.Add(escort);
            escort.transform.localScale = new Vector3(0.7f, 1.4f, 0.7f);
            escort.AddComponent<HealthBehaviour>();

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
                var director = root.AddComponent<EliteEncounterDirector>();
                Set(director, "startOnEnable", false);
                Set(director, "beginOnRoomEnter", false);
                Set(director, "spawnPoints", points);
                var table = ScriptableObject.CreateInstance<SpawnTable>();
                this.owned.Add(table);
                Set(table, "entries", new[]
                {
                    new SpawnTableEntry { Prefab = escort, Cost = 1 },
                    new SpawnTableEntry { Prefab = elite, Cost = 4 },
                });
                var slash = FormationOf(new FormationMember { Prefab = escort, Ratio = 1 });
                var eliteFormation = FormationOf(
                    new FormationMember { Prefab = elite, Required = true, Ratio = 1 },
                    new FormationMember { Prefab = escort, Ratio = 1 });
                Set(director, "spawnTable", table);
                Set(director, "formations", new[] { eliteFormation, slash });
                Set(director, "maximumBudget", 8);

                var eliteRadius = SpawnTelegraphTiming.MeasureCoverRadius(elite);
                var escortRadius = SpawnTelegraphTiming.MeasureCoverRadius(escort);
                Assert.That(eliteRadius, Is.EqualTo(0.7425f).Within(0.001f));
                Assert.That(escortRadius, Is.EqualTo(0.35f).Within(0.001f));

                director.BeginEncounter();
                Tick(director, 0f);

                Assert.That(director.AliveCount, Is.EqualTo(2));
                Assert.That(CountNamed(root, "RuneCircle"), Is.EqualTo(0));
                for (var i = 0; i < 2; i++)
                {
                    var spawned = FindSpawned(root.scene, $"Escort_W0_{i}");
                    Assert.That(spawned, Is.Not.Null, $"Escort_W0_{i}");
                    cleanup.Add(spawned);
                }
                var state = StateOf(director);
                state.NotifyEnemyDied();
                state.NotifyEnemyDied();

                Tick(director, 0f);

                Assert.That(director.AliveCount, Is.EqualTo(0));
                Assert.That(FindSpawned(root.scene, "EliteBody_W1_0"), Is.Null);
                var circles = Circles(root);
                Assert.That(circles, Has.Count.EqualTo(2));
                Assert.That(circles[0].localScale.x, Is.EqualTo(DiscDiameter(eliteRadius)).Within(0.001f));
                Assert.That(circles[1].localScale.x, Is.EqualTo(DiscDiameter(escortRadius)).Within(0.001f));
                Assert.That(circles[0].localScale.x, Is.GreaterThan(circles[1].localScale.x));

                Tick(director, SpawnTelegraphTiming.WarningSeconds * 0.5f);
                var view = root.GetComponentInChildren<SpawnTelegraphView>(true);
                Assert.That(view, Is.Not.Null);
                Assert.That(view.PillarRadiusAt(0), Is.EqualTo(eliteRadius * 0.5f).Within(0.001f));
                Assert.That(view.PillarRadiusAt(1), Is.EqualTo(escortRadius * 0.44f).Within(0.02f));
                Assert.That(view.PillarRadiusAt(0), Is.GreaterThan(view.PillarRadiusAt(1)));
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

        private Formation FormationOf(params FormationMember[] members)
        {
            var formation = ScriptableObject.CreateInstance<Formation>();
            this.owned.Add(formation);
            var field = typeof(Formation).GetField("members", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            field.SetValue(formation, members);
            return formation;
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

        private static WaveEncounterState StateOf(EliteEncounterDirector director)
        {
            var scriptField = typeof(EliteEncounterDirector).GetField(
                "squadScript",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(scriptField, Is.Not.Null);
            var script = scriptField.GetValue(director);
            var stateField = script.GetType().GetField("state", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(stateField, Is.Not.Null);
            return (WaveEncounterState)stateField.GetValue(script);
        }

        private static void Tick(EliteEncounterDirector director, float deltaTime)
        {
            var method = typeof(EliteEncounterDirector).GetMethod(
                "TickEncounter",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(director, new object[] { deltaTime });
        }

        private static void Set(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, fieldName);
            field.SetValue(target, value);
        }
    }
}
