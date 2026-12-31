using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools.Utils;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Tests.EditMode
{
    public class HordeWaveHierarchyEditModeTests
    {
        private const string Horde01ScenePath = "Assets/Scenes/Gameplay/Rooms/Combat_01.unity";

        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_01.unity", "Combat_01")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_02.unity", "Combat_02")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_03.unity", "Combat_03")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_04.unity", "Combat_04")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_05.unity", "Combat_05")]
        [TestCase("Assets/Scenes/Gameplay/Rooms/Combat_06.unity", "Combat_06")]
        public void HordeWaveDirector_IsChildOfRoom(string scenePath, string expectedRoomId)
        {
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assume.That(scene.IsValid(), Is.True);

            var director = Object.FindAnyObjectByType<RoomWaveDirector>();
            var room = Object.FindAnyObjectByType<RoomModule>();

            Assert.That(director, Is.Not.Null, $"{expectedRoomId} should contain RoomWaveDirector.");
            Assert.That(room, Is.Not.Null, $"{expectedRoomId} should contain a Room.");
            Assert.That(
                director.transform.IsChildOf(room.transform),
                Is.True,
                "RoomWaveDirector must be parented under Room so spawn points move with LevelModuleAlign.");
            Assert.That(
                director.transform.parent,
                Is.EqualTo(room.transform),
                "RoomWaveDirector should be a direct child of the Room root.");
            Assert.That(director.RoomId, Is.EqualTo(expectedRoomId));
        }

        [Test]
        public void HordeWaveDirector_SpawnPoints_FollowRoomWhenSnapped()
        {
            var scene = EditorSceneManager.OpenScene(Horde01ScenePath, OpenSceneMode.Single);
            Assume.That(scene.IsValid(), Is.True);

            var director = Object.FindAnyObjectByType<RoomWaveDirector>();
            var room = Object.FindAnyObjectByType<RoomModule>();
            Assume.That(director, Is.Not.Null);
            Assume.That(room, Is.Not.Null);
            Assume.That(director.transform.IsChildOf(room.transform), Is.True);

            var spawnRoot = director.transform.Find("WaveSpawnPoints");
            Assert.That(spawnRoot, Is.Not.Null);
            Assert.That(spawnRoot.childCount, Is.GreaterThan(0));

            var spawn = spawnRoot.GetChild(0);
            var delta = new Vector3(120f, 0f, 0f);
            var spawnBefore = spawn.position;
            room.transform.position += delta;

            Assert.That(
                spawn.position,
                Is.EqualTo(spawnBefore + delta).Using(new Vector3EqualityComparer(0.001f)),
                "Horde spawn world position must move with the Room LevelModule snap.");
        }
    }
}
