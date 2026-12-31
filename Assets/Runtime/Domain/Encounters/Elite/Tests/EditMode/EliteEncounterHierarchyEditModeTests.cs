using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools.Utils;
using RoomModule = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode
{
    public class EliteEncounterHierarchyEditModeTests
    {
        private const string EliteScenePath = "Assets/Scenes/Gameplay/Rooms/Elite.unity";

        [Test]
        public void EliteEncounter_IsChildOfRoom_InEliteScene()
        {
            var scene = EditorSceneManager.OpenScene(EliteScenePath, OpenSceneMode.Single);
            Assume.That(scene.IsValid(), Is.True);

            var director = Object.FindAnyObjectByType<EliteEncounterDirector>();
            var room = Object.FindAnyObjectByType<RoomModule>();

            Assert.That(director, Is.Not.Null, "Elite.unity should contain EliteEncounterDirector.");
            Assert.That(room, Is.Not.Null, "Elite.unity should contain a Room.");
            Assert.That(
                director.transform.IsChildOf(room.transform),
                Is.True,
                "EliteEncounter must be parented under Room so spawn points move with LevelModuleAlign.");
            Assert.That(
                director.transform.parent,
                Is.EqualTo(room.transform),
                "EliteEncounter should be a direct child of the Room root.");
        }

        [Test]
        public void EliteEncounter_SpawnPoints_FollowRoomWhenSnapped()
        {
            var scene = EditorSceneManager.OpenScene(EliteScenePath, OpenSceneMode.Single);
            Assume.That(scene.IsValid(), Is.True);

            var director = Object.FindAnyObjectByType<EliteEncounterDirector>();
            var room = Object.FindAnyObjectByType<RoomModule>();
            Assume.That(director, Is.Not.Null);
            Assume.That(room, Is.Not.Null);
            Assume.That(director.transform.IsChildOf(room.transform), Is.True);

            var eliteSpawn = director.transform.Find("EliteSpawn");
            Assert.That(eliteSpawn, Is.Not.Null);

            var delta = new Vector3(120f, 0f, 0f);
            var spawnBefore = eliteSpawn.position;
            room.transform.position += delta;

            Assert.That(
                eliteSpawn.position,
                Is.EqualTo(spawnBefore + delta).Using(new Vector3EqualityComparer(0.001f)),
                "Elite spawn world position must move with the Room LevelModule snap.");
        }
    }
}
