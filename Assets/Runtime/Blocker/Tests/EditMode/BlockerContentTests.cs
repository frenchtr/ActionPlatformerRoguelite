using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Blocker;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Blocker.Tests.EditMode
{
    public class BlockerContentTests
    {
        private const string PrefabPath = "Assets/Runtime/Blocker/Blocker.prefab";
        private const string FormationPath = "Assets/Runtime/Room/Formations/Formation_Blocker.asset";
        private const string MeleeFormationPath = "Assets/Runtime/Room/Formations/Formation_Melee.asset";
        private const string SpawnTablePath = "Assets/Runtime/Room/SpawnTable.asset";

        [Test]
        public void Prefab_IsTheBlocker()
        {
            var prefab = LoadPrefab();
            Assert.That(prefab.name, Is.EqualTo("Blocker"));

            Assert.That(prefab.GetComponent<EnemyGuardBehaviour>(), Is.Not.Null);

            var bridge = prefab.GetComponent<AICommandBridge>();
            Assert.That(bridge, Is.Not.Null);
            var bridgeObject = new SerializedObject(bridge);
            Assert.That(bridgeObject.FindProperty("faceFlipDelaySeconds").floatValue, Is.EqualTo(0.5f));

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
                Is.EqualTo("Assets/Runtime/AI/Graphs/Archetypes/AggressiveArchetype.asset"));

            var health = new SerializedObject(prefab.GetComponent<HealthBehaviour>());
            Assert.That(health.FindProperty("baseMaximum").floatValue, Is.EqualTo(120f));
            Assert.That(prefab.GetComponent<EnemyGoldValue>().Amount, Is.EqualTo(3));
            Assert.That(prefab.GetComponent<ExperienceRewardBehaviour>().Amount, Is.EqualTo(20f));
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
        public void SpawnTable_PricesTheBlockerAtTwo()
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
        public void Formation_Blocker_RequiresBlocker_AndFillsWithMelee()
        {
            var blocker = LoadPrefab();
            var melee = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Enemy/MeleeEnemy.prefab");
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            Assert.That(formation, Is.Not.Null);
            Assert.That(formation.name, Is.EqualTo("Formation_Blocker"));
            Assert.That(formation.Members.Count, Is.EqualTo(2));
            Assert.That(formation.Members[0].Prefab, Is.SameAs(blocker));
            Assert.That(formation.Members[0].Required, Is.True);
            Assert.That(formation.Members[1].Prefab, Is.SameAs(melee));
            Assert.That(formation.Members[1].Required, Is.False);
        }

        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_02.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_06.unity")]
        public void ActiveCombatRooms_FieldFormationBlocker_BesideRangedMix(string scenePath)
        {
            var blockerFormation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            var rangedMix = AssetDatabase.LoadAssetAtPath<Formation>(
                "Assets/Runtime/Room/Formations/Formation_RangedMix.asset");
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assume.That(scene.IsValid(), Is.True);

            var director = Object.FindAnyObjectByType<RoomWaveDirector>();
            Assert.That(director, Is.Not.Null, scenePath);

            var formations = new SerializedObject(director).FindProperty("formations");
            var foundBlocker = false;
            var foundRangedMix = false;
            for (var i = 0; i < formations.arraySize; i++)
            {
                var value = formations.GetArrayElementAtIndex(i).objectReferenceValue;
                if (value == blockerFormation)
                {
                    foundBlocker = true;
                }

                if (value == rangedMix)
                {
                    foundRangedMix = true;
                }
            }

            Assert.That(foundRangedMix, Is.True, scenePath);
            Assert.That(foundBlocker, Is.True, scenePath);
        }

        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_03.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_04.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_05.unity")]
        public void LaterCombatRooms_FieldFormationBlocker_BesideMelee(string scenePath)
        {
            var blockerFormation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            var meleeFormation = AssetDatabase.LoadAssetAtPath<Formation>(MeleeFormationPath);
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assume.That(scene.IsValid(), Is.True);

            var director = Object.FindAnyObjectByType<RoomWaveDirector>();
            Assert.That(director, Is.Not.Null, scenePath);

            var formations = new SerializedObject(director).FindProperty("formations");
            var foundBlocker = false;
            var foundMelee = false;
            for (var i = 0; i < formations.arraySize; i++)
            {
                var value = formations.GetArrayElementAtIndex(i).objectReferenceValue;
                if (value == blockerFormation)
                {
                    foundBlocker = true;
                }

                if (value == meleeFormation)
                {
                    foundMelee = true;
                }
            }

            Assert.That(foundMelee, Is.True, scenePath);
            Assert.That(foundBlocker, Is.True, scenePath);
        }

        [TestCase("Assets/Scenes/Gameplay/Rooms/TeachingHorde.unity")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_01.unity")]
        public void IntroRooms_DoNotFieldFormationBlocker(string scenePath)
        {
            var blockerFormation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assume.That(scene.IsValid(), Is.True);

            var director = Object.FindAnyObjectByType<RoomWaveDirector>();
            Assert.That(director, Is.Not.Null, scenePath);

            var formations = new SerializedObject(director).FindProperty("formations");
            for (var i = 0; i < formations.arraySize; i++)
            {
                Assert.That(
                    formations.GetArrayElementAtIndex(i).objectReferenceValue,
                    Is.Not.SameAs(blockerFormation),
                    scenePath);
            }
        }

        [Test]
        public void Prefab_ShowsShield_NotGreatsword()
        {
            var prefab = LoadPrefab();
            var transforms = prefab.GetComponentsInChildren<Transform>(true);
            var sawShield = false;
            var sawGreatsword = false;
            for (var i = 0; i < transforms.Length; i++)
            {
                var child = transforms[i];
                if (child.name == "Shield")
                {
                    sawShield = true;
                    Assert.That(child.gameObject.activeSelf, Is.True);
                }

                if (child.name == "Greatsword")
                {
                    sawGreatsword = true;
                    Assert.That(child.gameObject.activeSelf, Is.False);
                }
            }

            Assert.That(sawShield, Is.True);
            Assert.That(sawGreatsword, Is.True);
        }

        [Test]
        public void Schedule_WithOpeningWallet_PlacesAtLeastOneBlocker()
        {
            var blocker = LoadPrefab();
            var melee = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Runtime/Enemy/MeleeEnemy.prefab");
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(FormationPath);
            var meleeFormation = AssetDatabase.LoadAssetAtPath<Formation>(MeleeFormationPath);
            var table = AssetDatabase.LoadAssetAtPath<SpawnTable>(SpawnTablePath);
            Assert.That(formation, Is.Not.Null);
            Assert.That(meleeFormation, Is.Not.Null);
            Assert.That(table, Is.Not.Null);

            var waves = FormationSchedule.Build(
                new[] { meleeFormation, formation },
                table.Entries,
                walletCurrent: HordeBudgetScore.OpeningCap,
                maximumBudget: 0,
                pointCount: 20);

            Assert.That(waves, Is.Not.Empty);
            var sawBlocker = false;
            for (var i = 0; i < waves.Length; i++)
            {
                for (var p = 0; p < waves[i].Prefabs.Length; p++)
                {
                    if (waves[i].Prefabs[p] == blocker)
                    {
                        sawBlocker = true;
                        break;
                    }
                }
            }

            Assert.That(sawBlocker, Is.True);
            Assert.That(melee, Is.Not.Null);
        }

        private static GameObject LoadPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.That(prefab, Is.Not.Null, PrefabPath);
            return prefab;
        }
    }
}
