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
    public class FlankerEnemyContentTests
    {
        private const string PrefabPath = "Assets/Runtime/Enemy/FlankerEnemy.prefab";
        private const string FormationPath = "Assets/Runtime/Room/Formations/Formation_Flank.asset";
        private const string SpawnTablePath = "Assets/Runtime/Room/SpawnTable.asset";

        [Test]
        public void Prefab_IsTheFlankerEnemy()
        {
            var prefab = LoadPrefab();
            Assert.That(prefab.name, Is.EqualTo("FlankerEnemy"));

            var flank = prefab.GetComponent<FlankStrikeBehaviour>();
            Assert.That(flank, Is.Not.Null);
            var flankObject = new SerializedObject(flank);
            Assert.That(flankObject.FindProperty("telegraphDuration").floatValue, Is.EqualTo(0.6f));
            Assert.That(flankObject.FindProperty("damage").floatValue, Is.EqualTo(12f));
            Assert.That(flankObject.FindProperty("isParryable").boolValue, Is.True);
            Assert.That(flankObject.FindProperty("strikeDepth").floatValue, Is.EqualTo(1.2f));

            Assert.That(prefab.GetComponent<MeleeSlashBehaviour>(), Is.Null);
            var combat = prefab.GetComponents<AICombatBehaviourBase>();
            Assert.That(combat, Has.Length.EqualTo(1));
            Assert.That(combat[0], Is.InstanceOf<FlankStrikeBehaviour>());

            var config = prefab.GetComponent<AIEntityInstanceConfig>();
            Assert.That(config.IdleVerb, Is.InstanceOf<PatrolBehaviour>());
            Assert.That(
                AssetDatabase.GetAssetPath(config.BrainGraph),
                Is.EqualTo("Assets/Runtime/AI/Graphs/Archetypes/AggressiveArchetype.asset"));

            var health = new SerializedObject(prefab.GetComponent<HealthBehaviour>());
            Assert.That(health.FindProperty("baseMaximum").floatValue, Is.EqualTo(100f));
            Assert.That(prefab.GetComponent<EnemyGoldValue>().Amount, Is.EqualTo(2));
            Assert.That(prefab.GetComponent<ExperienceRewardBehaviour>().Amount, Is.EqualTo(15f));
            Assert.That(prefab.GetComponent<KillableBehaviour>(), Is.Not.Null);
            Assert.That(prefab.GetComponent<EnemyDeath>(), Is.Not.Null);
        }

        [Test]
        public void SpawnTable_PricesTheFlankerAtTwo()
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
                Assert.That(entries[i].Cost, Is.EqualTo(2));
            }

            Assert.That(found, Is.True);
        }

        [Test]
        public void Formation_Flank_RequiresTheFlankerAndFillsWithMelee()
        {
            var flanker = LoadPrefab();
            var melee = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Enemy/MeleeEnemy.prefab");
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            Assert.That(formation, Is.Not.Null);
            Assert.That(formation.name, Is.EqualTo("Formation_Flank"));
            Assert.That(formation.Members.Count, Is.EqualTo(2));
            Assert.That(formation.Members[0].Prefab, Is.SameAs(flanker));
            Assert.That(formation.Members[0].Required, Is.True);
            Assert.That(formation.Members[1].Prefab, Is.SameAs(melee));
            Assert.That(formation.Members[1].Required, Is.False);
        }

        [Test]
        public void FormationSchedule_ShareTwo_PlacesTheFlanker()
        {
            var flanker = LoadPrefab();
            var melee = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Enemy/MeleeEnemy.prefab");
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            var meleeFormation = AssetDatabase.LoadAssetAtPath<Formation>(
                "Assets/Runtime/Room/Formations/Formation_Melee.asset");
            var table = AssetDatabase.LoadAssetAtPath<SpawnTable>(SpawnTablePath);

            var waves = FormationSchedule.Build(
                new[] { formation, meleeFormation },
                table.Entries,
                walletCurrent: 2,
                maximumBudget: 2,
                pointCount: 8);

            Assert.That(waves, Is.Not.Empty);
            Assert.That(waves[0].Prefabs, Does.Contain(flanker));
        }

        [Test]
        public void FormationSchedule_TeachingPurse_PlacesTheFlanker()
        {
            var flanker = LoadPrefab();
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            var meleeFormation = AssetDatabase.LoadAssetAtPath<Formation>(
                "Assets/Runtime/Room/Formations/Formation_Melee.asset");
            var table = AssetDatabase.LoadAssetAtPath<SpawnTable>(SpawnTablePath);

            // Matches EnchantedForestTraining / TeachingHorde: max 3, three spawn points.
            var waves = FormationSchedule.Build(
                new[] { meleeFormation, formation },
                table.Entries,
                walletCurrent: 8,
                maximumBudget: 3,
                pointCount: 3);

            Assert.That(waves, Is.Not.Empty);
            var sawFlanker = false;
            for (var i = 0; i < waves.Length; i++)
            {
                for (var p = 0; p < waves[i].Prefabs.Length; p++)
                {
                    if (waves[i].Prefabs[p] == flanker)
                    {
                        sawFlanker = true;
                    }
                }
            }

            Assert.That(sawFlanker, Is.True);
        }

        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_01.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_02.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_03.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_04.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_05.unity")]
        public void HordeRoom_FieldsFormationFlank(string scenePath)
        {
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assume.That(scene.IsValid(), Is.True);

            var director = Object.FindAnyObjectByType<RoomWaveDirector>();
            Assert.That(director, Is.Not.Null, scenePath);
            Assert.That(DirectorFieldsFormation(director, formation), Is.True, scenePath);
        }

        [TestCase("Assets/Runtime/Arena/FirstArenaLevel.prefab")]
        [TestCase("Assets/Scenes/SyntyKitbash/EnchantedForestTraining.prefab")]
        [TestCase("Assets/Runtime/Environments/TeachingHorde.prefab")]
        [TestCase("Assets/Runtime/Environments/Combat_06.prefab")]
        public void WaveHostPrefab_FieldsFormationFlank(string prefabPath)
        {
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            Assert.That(root, Is.Not.Null, prefabPath);

            var director = root.GetComponentInChildren<RoomWaveDirector>(true);
            Assert.That(director, Is.Not.Null, prefabPath);
            Assert.That(DirectorFieldsFormation(director, formation), Is.True, prefabPath);
        }

        private static bool DirectorFieldsFormation(RoomWaveDirector director, Formation formation)
        {
            var formations = new SerializedObject(director).FindProperty("formations");
            for (var i = 0; i < formations.arraySize; i++)
            {
                if (formations.GetArrayElementAtIndex(i).objectReferenceValue == formation)
                {
                    return true;
                }
            }

            return false;
        }

        private static GameObject LoadPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, PrefabPath);
            return prefab;
        }
    }
}
