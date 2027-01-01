using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.Tests.EditMode
{
    public class MeleeEnemyContentTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/Enemies/MeleeEnemy.prefab";
        private const string FormationPath = "Assets/Runtime/Content/Encounters/Formations/Formation_Melee.asset";
        private const string SpawnTablePath = "Assets/Runtime/Content/Encounters/SpawnTable.asset";

        [Test]
        public void Prefab_IsTheMeleeEnemy()
        {
            var prefab = LoadPrefab();
            Assert.That(prefab.name, Is.EqualTo("MeleeEnemy"));

            var slash = prefab.GetComponent<MeleeSlashBehaviour>();
            Assert.That(slash, Is.Not.Null);
            var slashObject = new SerializedObject(slash);
            Assert.That(slashObject.FindProperty("telegraphDuration").floatValue, Is.EqualTo(0.25f));
            Assert.That(slashObject.FindProperty("damage").floatValue, Is.EqualTo(20f));
            Assert.That(slashObject.FindProperty("isParryable").boolValue, Is.True);
            Assert.That(slashObject.FindProperty("lungeDistance").floatValue, Is.EqualTo(0f));
            Assert.That(slashObject.FindProperty("baseSwipeCount").intValue, Is.EqualTo(1));
            Assert.That(slashObject.FindProperty("usePhaseSwipeCount").boolValue, Is.False);

            var combat = prefab.GetComponents<AICombatBehaviourBase>();
            Assert.That(combat, Has.Length.EqualTo(1));
            Assert.That(combat[0], Is.InstanceOf<MeleeSlashBehaviour>());

            var config = prefab.GetComponent<AIEntityInstanceConfig>();
            Assert.That(config.IdleVerb, Is.InstanceOf<PatrolBehaviour>());
            Assert.That(
                AssetDatabase.GetAssetPath(config.BrainGraph),
                Is.EqualTo("Assets/Runtime/Content/Enemies/AI/Graphs/Archetypes/AggressiveArchetype.asset"));

            var health = new SerializedObject(prefab.GetComponent<HealthBehaviour>());
            Assert.That(health.FindProperty("baseMaximum").floatValue, Is.EqualTo(100f));
            Assert.That(prefab.GetComponent<EnemyGoldValue>().Amount, Is.EqualTo(2));
            Assert.That(prefab.GetComponent<ExperienceRewardBehaviour>().Amount, Is.EqualTo(15f));
            Assert.That(prefab.GetComponent<KillableBehaviour>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<EnemyDeath>(), Is.Not.Null);
            var killable = new SerializedObject(prefab.GetComponent<KillableBehaviour>());
            Assert.That(killable.FindProperty("destroyOnKill").boolValue, Is.False);

            var behaviours = prefab.GetComponentsInChildren<MonoBehaviour>(true);
            for (var i = 0; i < behaviours.Length; i++)
            {
                Assert.That(behaviours[i], Is.Not.Null);
                Assert.That(behaviours[i].GetType().Name, Is.Not.EqualTo("ContactDamageBehaviour"));
            }
        }

        [Test]
        public void Prefab_ShowsTheGoblin_NotTheCapsule()
        {
            var prefab = LoadPrefab();
            var capsule = prefab.transform.Find("GFX/Capsule");
            Assert.That(capsule, Is.Not.Null);
            Assert.That(capsule.gameObject.activeSelf, Is.False);

            AssertRenderersAvoidCapsule(prefab.GetComponent<DamageHitFlash>(), "renderers");
            AssertRenderersAvoidCapsule(prefab.GetComponent<AttackActiveFeedback>(), "bodyRenderers");

            var movement = new SerializedObject(prefab.GetComponent<CharacterMovementController>());
            Assert.That(movement.FindProperty("turnaroundSeconds").floatValue, Is.GreaterThan(0.2f));
            Assert.That(movement.FindProperty("yawFacing").boolValue, Is.True);
        }

        [Test]
        public void SpawnTable_PricesTheMeleeEnemyAtOne()
        {
            var prefab = LoadPrefab();
            var table = AssetDatabase.LoadAssetAtPath<SpawnTable>(SpawnTablePath);
            Assert.That(table, Is.Not.Null);

            var found = false;
            var entries = table.Entries;
            for (var i = 0; i < entries.Count; i++)
            {
                if (entries[i].Prefab != prefab)
                {
                    continue;
                }

                found = true;
                Assert.That(entries[i].Cost, Is.EqualTo(1));
            }

            Assert.That(found, Is.True);
        }

        [Test]
        public void Formation_Melee_ContainsOnlyTheMeleeEnemy()
        {
            var prefab = LoadPrefab();
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            Assert.That(formation, Is.Not.Null);
            Assert.That(formation.name, Is.EqualTo("Formation_Melee"));
            Assert.That(formation.Members.Count, Is.EqualTo(1));
            Assert.That(formation.Members[0].Prefab, Is.SameAs(prefab));
        }

        [TestCase("Assets/Scenes/Gameplay/Rooms/TeachingHorde.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_01.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_03.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_04.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_05.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_06.unity")]
        public void HordeRoom_FieldsFormationMelee(string scenePath)
        {
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assume.That(scene.IsValid(), Is.True);

            var director = Object.FindAnyObjectByType<RoomWaveDirector>();
            Assert.That(director, Is.Not.Null, scenePath);

            var formations = new SerializedObject(director).FindProperty("formations");
            var found = false;
            for (var i = 0; i < formations.arraySize; i++)
            {
                if (formations.GetArrayElementAtIndex(i).objectReferenceValue == formation)
                {
                    found = true;
                }
            }

            Assert.That(found, Is.True, scenePath);
        }

        private static GameObject LoadPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, PrefabPath);
            return prefab;
        }

        private static void AssertRenderersAvoidCapsule(Component host, string propertyName)
        {
            Assert.That(host, Is.Not.Null, propertyName);
            var renderers = new SerializedObject(host).FindProperty(propertyName);
            Assert.That(renderers.arraySize, Is.GreaterThan(0), propertyName);
            for (var i = 0; i < renderers.arraySize; i++)
            {
                var renderer = renderers.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
                Assert.That(renderer, Is.Not.Null, propertyName);
                Assert.That(renderer.gameObject.name, Is.Not.EqualTo("Capsule"), propertyName);
                Assert.That(renderer.gameObject.activeSelf, Is.True, renderer.gameObject.name);
            }
        }
    }
}
