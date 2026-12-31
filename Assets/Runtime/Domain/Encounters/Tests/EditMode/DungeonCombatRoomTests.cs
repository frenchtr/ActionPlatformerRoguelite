using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Rooms.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public sealed class DungeonCombatRoomTests
    {
        private const string PrefabPath = "Assets/Runtime/Content/Rooms/Environments/Combat_06.prefab";
        private const string ScenePath = "Assets/Scenes/Gameplay/Rooms/Combat_06.unity";
        private const string MeleeFormationPath = "Assets/Runtime/Content/Encounters/Formations/Formation_Melee.asset";

        [Test]
        public void Prefab_UsesDungeonShell_AndHordeSequencing()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                AssertCombatShell(root, prefabInstance: false);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void CombatScene_InstancesTheDungeonCombatPrefab()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.That(roots.Length, Is.EqualTo(1));
                var root = roots[0];
                Assert.That(
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root),
                    Is.EqualTo(PrefabPath));
                AssertCombatShell(root, prefabInstance: true);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void AssertCombatShell(GameObject root, bool prefabInstance)
        {
            Assert.That(root.name, Is.EqualTo("Combat_06"));
            Assert.That(root.transform.Find("SetDressing"), Is.Null);
            Assert.That(root.transform.Find("Campfire"), Is.Null);
            Assert.That(root.GetComponentInChildren<RestHealInteractable>(true), Is.Null);
            Assert.That(root.transform.Find("Shell"), Is.Not.Null);
            Assert.That(CountNamed(root.transform, "SM_Env_Tiles_02"), Is.GreaterThan(0));
            Assert.That(root.transform.Find("ChamberLight"), Is.Not.Null);

            var module = root.GetComponent<LevelModule>();
            Assert.That(module, Is.Not.Null);
            Assert.That(module.PreviousCoupler, Is.Not.Null);
            Assert.That(module.NextCoupler, Is.Not.Null);
            Assert.That(module.PreviousCoupler.transform.localPosition.x, Is.EqualTo(-25f).Within(0.01f));
            Assert.That(module.NextCoupler.transform.localPosition.x, Is.EqualTo(25f).Within(0.01f));

            var room = root.GetComponent<RoomModule>();
            Assert.That(room, Is.Not.Null);
            Assert.That(room.RoomType, Is.EqualTo(RoomType.Horde));
            Assert.That(room.RoomId, Is.EqualTo("Combat_06"));
            Assert.That(room.LevelModule, Is.SameAs(module));

            var enter = root.transform.Find("Triggers/Enter").GetComponent<BoxCollider>();
            Assert.That(enter.isTrigger, Is.True);
            Assert.That(enter.size.x, Is.GreaterThanOrEqualTo(50f));
            Assert.That(
                enter.bounds.min.x,
                Is.LessThanOrEqualTo(module.PreviousCoupler.transform.position.x));
            Assert.That(
                enter.bounds.max.x,
                Is.GreaterThanOrEqualTo(module.NextCoupler.transform.position.x));

            var west = root.transform.Find("Doors/DoorWest");
            var east = root.transform.Find("Doors/DoorEast");
            Assert.That(west, Is.Not.Null);
            Assert.That(east, Is.Not.Null);

            var director = root.GetComponentInChildren<RoomWaveDirector>(true);
            Assert.That(director, Is.Not.Null);
            Assert.That(director.transform.parent, Is.EqualTo(root.transform));
            Assert.That(director.RoomId, Is.EqualTo("Combat_06"));
            Assert.That(director.WaitsForRoomEnter, Is.True);

            var formation = AssetDatabase.LoadAssetAtPath<Formation>(MeleeFormationPath);
            var formations = new SerializedObject(director).FindProperty("formations");
            var foundFormation = false;
            for (var i = 0; i < formations.arraySize; i++)
            {
                if (formations.GetArrayElementAtIndex(i).objectReferenceValue == formation)
                {
                    foundFormation = true;
                }
            }

            Assert.That(foundFormation, Is.True);

            var spawns = root.transform.Find("RoomWaveDirector/WaveSpawnPoints");
            Assert.That(spawns, Is.Not.Null);
            Assert.That(spawns.childCount, Is.GreaterThanOrEqualTo(6));

            var westX = west.position.x;
            var eastX = east.position.x;
            var minDoor = Mathf.Min(westX, eastX);
            var maxDoor = Mathf.Max(westX, eastX);
            for (var i = 0; i < spawns.childCount; i++)
            {
                var point = spawns.GetChild(i);
                Assert.That(point.GetComponent<EnemySpawnPoint>(), Is.Not.Null, point.name);
                Assert.That(point.position.x, Is.GreaterThan(minDoor), point.name);
                Assert.That(point.position.x, Is.LessThan(maxDoor), point.name);
                Assert.That(point.position.y, Is.EqualTo(0f).Within(0.05f), point.name);
                Assert.That(point.position.z, Is.GreaterThanOrEqualTo(-7.5f), point.name);
                Assert.That(point.position.z, Is.LessThanOrEqualTo(5f), point.name);

                for (var other = i + 1; other < spawns.childCount; other++)
                {
                    var flat = point.position - spawns.GetChild(other).position;
                    flat.y = 0f;
                    Assert.That(
                        flat.magnitude,
                        Is.GreaterThanOrEqualTo(WaveSpawnLayout.DefaultMinSpacing - 0.01f),
                        point.name);
                }
            }

            if (prefabInstance)
            {
                Assert.That(PrefabUtility.IsPartOfPrefabInstance(root), Is.True);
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
