using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Rooms.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public sealed class DungeonEncounterRoomTests
    {
        private const string ElitePrefabPath = "Assets/Runtime/Content/Rooms/Environments/Elite.prefab";
        private const string BossPrefabPath = "Assets/Runtime/Content/Rooms/Environments/Boss.prefab";
        private const string EliteScenePath = "Assets/Scenes/Gameplay/Rooms/Elite.unity";
        private const string BossScenePath = "Assets/Scenes/Gameplay/Rooms/Boss.unity";
        private const string BossActorPath = "Assets/Runtime/Content/Encounters/Boss/Boss.prefab";
        private const string EliteFormationPath = "Assets/Runtime/Content/Encounters/Formations/Formation_Elite.asset";

        [Test]
        public void ElitePrefab_UsesDungeonShell_AndKeepsTheEliteEncounter()
        {
            var root = PrefabUtility.LoadPrefabContents(ElitePrefabPath);
            try
            {
                AssertElite(root);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void EliteScene_InstancesTheDungeonElitePrefab()
        {
            var scene = EditorSceneManager.OpenScene(EliteScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots.Length, Is.EqualTo(1));
                Assert.That(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(roots[0]),
                    Is.EqualTo(ElitePrefabPath));
                AssertElite(roots[0]);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void BossPrefab_UsesDungeonShell_AndKeepsTheBoss()
        {
            var root = PrefabUtility.LoadPrefabContents(BossPrefabPath);
            try
            {
                AssertBoss(root);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void BossScene_InstancesTheDungeonBossPrefab()
        {
            var scene = EditorSceneManager.OpenScene(BossScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots.Length, Is.EqualTo(1));
                Assert.That(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(roots[0]),
                    Is.EqualTo(BossPrefabPath));
                AssertBoss(roots[0]);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void AssertElite(GameObject root)
        {
            AssertShell(root, "Elite", RoomType.Elite);

            var director = root.GetComponentInChildren<EliteEncounterDirector>(true);
            Assert.That(director, Is.Not.Null);
            Assert.That(director.transform.parent, Is.EqualTo(root.transform));
            Assert.That(director.RoomId, Is.EqualTo("Elite"));
            Assert.That(director.transform.Find("EliteSpawn"), Is.Not.Null);
            Assert.That(director.transform.Find("EscortSpawn_0"), Is.Not.Null);
            Assert.That(director.transform.Find("EscortSpawn_1"), Is.Not.Null);
            Assert.That(director.transform.Find("SpareSpawn_0"), Is.Not.Null);
            Assert.That(director.transform.Find("SpareSpawn_1"), Is.Not.Null);

            var formation = AssetDatabase.LoadAssetAtPath<Formation>(EliteFormationPath);
            var serialized = new SerializedObject(director);
            var formations = serialized.FindProperty("formations");
            var found = false;
            for (var i = 0; i < formations.arraySize; i++)
            {
                if (formations.GetArrayElementAtIndex(i).objectReferenceValue == formation)
                {
                    found = true;
                }
            }

            Assert.That(found, Is.True);
            AssertSpawnsBetweenDoors(root, director.transform);
        }

        private static void AssertBoss(GameObject root)
        {
            AssertShell(root, "Boss", RoomType.Boss);

            var boss = root.transform.Find("Boss");
            Assert.That(boss, Is.Not.Null);
            Assert.That(boss.parent, Is.EqualTo(root.transform));
            Assert.That(
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(boss.gameObject),
                Is.EqualTo(BossActorPath));

            var activator = boss.GetComponent<BossEncounterActivator>();
            Assert.That(activator, Is.Not.Null);
            var west = root.transform.Find("Doors/DoorWest").position.x;
            var east = root.transform.Find("Doors/DoorEast").position.x;
            Assert.That(boss.position.x, Is.GreaterThan(Mathf.Min(west, east)));
            Assert.That(boss.position.x, Is.LessThan(Mathf.Max(west, east)));
        }

        private static void AssertShell(GameObject root, string roomId, RoomType roomType)
        {
            Assert.That(root.name, Is.EqualTo(roomId));
            Assert.That(root.transform.Find("SetDressing"), Is.Null);
            Assert.That(root.transform.Find("Campfire"), Is.Null);
            Assert.That(root.GetComponentInChildren<RestHealInteractable>(true), Is.Null);
            Assert.That(root.transform.Find("Shell"), Is.Not.Null);
            Assert.That(CountNamed(root.transform, "SM_Env_Tiles_02"), Is.GreaterThan(0));
            Assert.That(root.transform.Find("ChamberLight"), Is.Not.Null);
            Assert.That(root.transform.Find("Doors/DoorWest"), Is.Not.Null);
            Assert.That(root.transform.Find("Doors/DoorEast"), Is.Not.Null);

            var module = root.GetComponent<LevelModule>();
            Assert.That(module, Is.Not.Null);
            Assert.That(module.PreviousCoupler.transform.localPosition.x, Is.EqualTo(-25f).Within(0.01f));
            Assert.That(module.NextCoupler.transform.localPosition.x, Is.EqualTo(25f).Within(0.01f));

            var room = root.GetComponent<RoomModule>();
            Assert.That(room, Is.Not.Null);
            Assert.That(room.RoomType, Is.EqualTo(roomType));
            Assert.That(room.RoomId, Is.EqualTo(roomId));

            var enter = root.transform.Find("Triggers/Enter").GetComponent<BoxCollider>();
            Assert.That(enter.isTrigger, Is.True);
            Assert.That(enter.size.x, Is.GreaterThanOrEqualTo(50f));
        }

        private static void AssertSpawnsBetweenDoors(GameObject root, Transform director)
        {
            var west = root.transform.Find("Doors/DoorWest").position.x;
            var east = root.transform.Find("Doors/DoorEast").position.x;
            for (var i = 0; i < director.childCount; i++)
            {
                var point = director.GetChild(i);
                Assert.That(point.position.x, Is.GreaterThan(Mathf.Min(west, east)));
                Assert.That(point.position.x, Is.LessThan(Mathf.Max(west, east)));
            }
        }

        private static int CountNamed(Transform parent, string name)
        {
            var count = parent.name == name ? 1 : 0;
            for (var i = 0; i < parent.childCount; i++)
            {
                count += CountNamed(parent.GetChild(i), name);
            }

            return count;
        }
    }
}
