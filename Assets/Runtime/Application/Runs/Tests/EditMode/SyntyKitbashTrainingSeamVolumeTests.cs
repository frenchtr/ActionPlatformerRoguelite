using NUnit.Framework;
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

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Tests.EditMode
{
    /// <summary>
    /// TeachingHorde seam. The run loads the dungeon prefab, not the forest kitbash.
    /// </summary>
    public class SyntyKitbashTrainingSeamVolumeTests
    {
        private const string TeachingPrefabPath = "Assets/Runtime/Content/Rooms/Environments/TeachingHorde.prefab";
        private const string ScenePath = "Assets/Scenes/Gameplay/Rooms/TeachingHorde.unity";
        private const string MeleeFormationPath = "Assets/Runtime/Content/Encounters/Formations/Formation_Melee.asset";

        [Test]
        public void Teaching_EnterSpansCouplers_AndKeepsTeachingWaveDirector()
        {
            var root = PrefabUtility.LoadPrefabContents(TeachingPrefabPath);
            try
            {
                AssertTeachingShell(root);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void TeachingScene_InstancesTheDungeonTeachingPrefab()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots.Length, Is.EqualTo(1));
                Assert.That(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(roots[0]),
                    Is.EqualTo(TeachingPrefabPath));
                AssertTeachingShell(roots[0]);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void AssertTeachingShell(GameObject root)
        {
            Assert.That(root.name, Is.EqualTo(TeachingWaveConfig.RoomId));
            Assert.That(root.transform.Find("SetDressing"), Is.Null);
            Assert.That(root.transform.Find("Campfire"), Is.Null);
            Assert.That(root.GetComponentInChildren<RestHealInteractable>(true), Is.Null);
            Assert.That(CountNamed(root.transform, "SM_Env_Tiles_02"), Is.GreaterThan(0));
            Assert.That(root.transform.Find("Doors/DoorWest"), Is.Not.Null);
            Assert.That(root.transform.Find("Doors/DoorEast"), Is.Not.Null);

            var module = root.GetComponent<LevelModule>();
            Assert.That(module, Is.Not.Null);
            Assert.That(module.PreviousCoupler.transform.localPosition.x, Is.EqualTo(-25f).Within(0.01f));
            Assert.That(module.NextCoupler.transform.localPosition.x, Is.EqualTo(25f).Within(0.01f));

            var room = root.GetComponent<RoomModule>();
            Assert.That(room, Is.Not.Null);
            Assert.That(room.RoomType, Is.EqualTo(RoomType.Horde));
            Assert.That(room.RoomId, Is.EqualTo(TeachingWaveConfig.RoomId));

            var enter = root.transform.Find("Triggers/Enter").GetComponent<BoxCollider>();
            Assert.That(enter.isTrigger, Is.True);
            Assert.That(enter.size.x, Is.GreaterThanOrEqualTo(50f));
            Assert.That(enter.bounds.min.x, Is.LessThanOrEqualTo(module.PreviousCoupler.transform.position.x));
            Assert.That(enter.bounds.max.x, Is.GreaterThanOrEqualTo(module.NextCoupler.transform.position.x));

            var director = root.GetComponentInChildren<RoomWaveDirector>(true);
            Assert.That(director, Is.Not.Null);
            Assert.That(director.transform.parent, Is.EqualTo(root.transform));
            Assert.That(director.RoomId, Is.EqualTo(TeachingWaveConfig.RoomId));
            Assert.That(director.WaitsForRoomEnter, Is.True);

            var serialized = new SerializedObject(director);
            Assert.That(serialized.FindProperty("maximumBudget").intValue, Is.EqualTo(TeachingWaveConfig.EnemyCount));
            var formation = AssetDatabase.LoadAssetAtPath<Formation>(MeleeFormationPath);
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

            var spawns = root.transform.Find("RoomWaveDirector/WaveSpawnPoints");
            Assert.That(spawns, Is.Not.Null);
            Assert.That(spawns.Find("Spawn_0"), Is.Not.Null);
            Assert.That(spawns.Find("Spawn_1"), Is.Not.Null);
            Assert.That(spawns.Find("Spawn_2"), Is.Not.Null);
            Assert.That(
                WaveSpawnLayout.ResolveCount(TeachingWaveConfig.EnemyCount, spawns.childCount),
                Is.EqualTo(TeachingWaveConfig.EnemyCount));

            var west = root.transform.Find("Doors/DoorWest").position.x;
            var east = root.transform.Find("Doors/DoorEast").position.x;
            for (var i = 0; i < spawns.childCount; i++)
            {
                var point = spawns.GetChild(i);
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
