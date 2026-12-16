using System.Reflection;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy.Tests.EditMode
{
    public class RangedEnemyContentTests
    {
        private const string PrefabPath = "Assets/Runtime/Enemy/RangedEnemy.prefab";
        private const string MeleePrefabPath = "Assets/Runtime/Enemy/MeleeEnemy.prefab";
        private const string FormationPath = "Assets/Runtime/Room/Formations/Formation_RangedMix.asset";
        private const string SpawnTablePath = "Assets/Runtime/Room/SpawnTable.asset";
        private const string BrainPath = "Assets/Runtime/AI/Graphs/Archetypes/RangedChaffArchetype.asset";
        private const string Combat02Path = "Assets/Scenes/Gameplay/Rooms/Combat_02.unity";
        private const string Combat06Path = "Assets/Scenes/Gameplay/Rooms/Combat_06.unity";

        [Test]
        public void Prefab_IsTheRangedChaff()
        {
            var prefab = LoadPrefab();
            Assert.That(prefab.name, Is.EqualTo("RangedEnemy"));

            var shot = prefab.GetComponent<RangedShotBehaviour>();
            Assert.That(shot, Is.Not.Null);
            var shotObject = new SerializedObject(shot);
            Assert.That(shotObject.FindProperty("telegraphDuration").floatValue, Is.EqualTo(0.4f));
            Assert.That(shotObject.FindProperty("recoveryDuration").floatValue, Is.EqualTo(0.7f));
            Assert.That(shotObject.FindProperty("charge").floatValue, Is.EqualTo(1f));
            Assert.That(shotObject.FindProperty("isParryable").boolValue, Is.True);
            var bow = shotObject.FindProperty("bowPrefab").objectReferenceValue as GameObject;
            Assert.That(bow, Is.Not.Null);
            Assert.That(AssetDatabase.GetAssetPath(bow), Is.EqualTo("Assets/Runtime/Weapon/Bow.prefab"));
            Assert.That(prefab.GetComponent<MeleeSlashBehaviour>(), Is.Null);

            var combat = prefab.GetComponents<AICombatBehaviourBase>();
            Assert.That(combat, Has.Length.EqualTo(1));
            Assert.That(combat[0], Is.InstanceOf<RangedShotBehaviour>());

            var config = prefab.GetComponent<AIEntityInstanceConfig>();
            Assert.That(config.IdleVerb, Is.InstanceOf<PatrolBehaviour>());
            Assert.That(AssetDatabase.GetAssetPath(config.BrainGraph), Is.EqualTo(BrainPath));
            Assert.That(config.LongAttackRange, Is.EqualTo(12f));
            Assert.That(config.AggroDetectionRange, Is.EqualTo(16f));
            Assert.That(shotObject.FindProperty("laneSize").vector3Value.x, Is.EqualTo(16f));
            Assert.That(shotObject.FindProperty("laneOffset").vector3Value.x, Is.EqualTo(8.4f));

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
        public void Prefab_MountsThePlayerBow()
        {
            var prefab = LoadPrefab();
            var capsule = prefab.transform.Find("GFX/Capsule");
            Assert.That(capsule, Is.Not.Null);
            Assert.That(capsule.gameObject.activeSelf, Is.False);
            Assert.That(prefab.transform.Find("GFX/Bow"), Is.Null);

            var instance = Object.Instantiate(prefab);
            try
            {
                InvokeMessage(instance.GetComponent<RangedShotBehaviour>(), "OnEnable");
                var mounted = instance.GetComponentsInChildren<Transform>(true);
                var found = false;
                for (var i = 0; i < mounted.Length; i++)
                {
                    if (mounted[i].name == "RiggedBow")
                    {
                        found = true;
                        break;
                    }
                }

                Assert.That(found, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        [Test]
        public void SpawnTable_PricesTheRangedEnemyAtOne()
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
        public void Formation_RangedMix_LeadsWithTheArcher()
        {
            var ranged = LoadPrefab();
            var melee = AssetDatabase.LoadAssetAtPath<GameObject>(MeleePrefabPath);
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            Assert.That(formation, Is.Not.Null);
            Assert.That(formation.name, Is.EqualTo("Formation_RangedMix"));
            Assert.That(formation.Members.Count, Is.EqualTo(2));
            Assert.That(formation.Members[0].Prefab, Is.SameAs(ranged));
            Assert.That(formation.Members[0].Required, Is.False);
            Assert.That(formation.Members[0].Ratio, Is.EqualTo(1));
            Assert.That(formation.Members[1].Prefab, Is.SameAs(melee));
            Assert.That(formation.Members[1].Required, Is.False);
            Assert.That(formation.Members[1].Ratio, Is.EqualTo(2));
        }

        [TestCase(Combat02Path)]
        [TestCase(Combat06Path)]
        public void ActiveCombatRooms_FieldTheRangedMix(string scenePath)
        {
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            try
            {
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
                        break;
                    }
                }

                Assert.That(found, Is.True, scenePath);
            }
            finally
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        private static GameObject LoadPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, PrefabPath);
            return prefab;
        }

        private static void InvokeMessage(object target, string methodName)
        {
            var method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, methodName);
            method.Invoke(target, null);
        }
    }
}
