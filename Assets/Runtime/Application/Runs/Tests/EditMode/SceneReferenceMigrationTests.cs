using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Tests.EditMode.Runs
{
    public class SceneReferenceMigrationTests
    {
        [Test]
        public void Recipe_LegacySceneStrings_LoadAsSceneNames()
        {
            var recipe = ScriptableObject.CreateInstance<RunRoomSequenceRecipe>();
            var serialized = new SerializedObject(recipe);

            SetBookend(serialized, "homeScene", "homeSceneName", "CustomHome");
            SetBookend(serialized, "gateScene", "gateSceneName", "CustomGate");
            SetBookend(serialized, "bossScene", "bossSceneName", "CustomBoss");

            var pools = serialized.FindProperty("midRoomPools");
            pools.arraySize = 1;
            var pool = pools.GetArrayElementAtIndex(0);
            pool.FindPropertyRelative("roomType").intValue = (int)RoomType.Horde;
            pool.FindPropertyRelative("weight").floatValue = 1f;
            pool.FindPropertyRelative("scenes").arraySize = 0;
            var legacyNames = pool.FindPropertyRelative("sceneNames");
            legacyNames.arraySize = 2;
            legacyNames.GetArrayElementAtIndex(0).stringValue = "Horde_01";
            legacyNames.GetArrayElementAtIndex(1).stringValue = "Horde_02";

            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(recipe.HomeSceneName, Is.EqualTo("CustomHome"));
            Assert.That(recipe.GateSceneName, Is.EqualTo("CustomGate"));
            Assert.That(recipe.BossSceneName, Is.EqualTo("CustomBoss"));
            Assert.That(recipe.MidRoomPools[0].SceneNames, Is.EqualTo(new[] { "Horde_01", "Horde_02" }));

            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void ChainEntry_LegacySceneName_Loads()
        {
            var definition = ScriptableObject.CreateInstance<EncounterChainDefinition>();
            var serialized = new SerializedObject(definition);
            var entries = serialized.FindProperty("entries");
            entries.arraySize = 1;
            var entry = entries.GetArrayElementAtIndex(0);
            entry.FindPropertyRelative("sceneName").stringValue = "Elite";
            entry.FindPropertyRelative("roomType").intValue = (int)RoomType.Elite;
            var scene = entry.FindPropertyRelative("scene");
            scene.FindPropertyRelative("sceneName").stringValue = string.Empty;
            scene.FindPropertyRelative("assetGuid").stringValue = string.Empty;

            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(definition.GetEntry(0).SceneName, Is.EqualTo("Elite"));
            Assert.That(definition.GetEntry(0).RoomType, Is.EqualTo(RoomType.Elite));

            Object.DestroyImmediate(definition);
        }

        [Test]
        public void RunController_LegacyCapSceneName_Loads()
        {
            var host = new GameObject("run-controller");
            var controller = host.AddComponent<RunController>();
            var serialized = new SerializedObject(controller);
            var scene = serialized.FindProperty("hubWestGateScene");
            scene.FindPropertyRelative("sceneName").stringValue = string.Empty;
            scene.FindPropertyRelative("assetGuid").stringValue = string.Empty;
            serialized.FindProperty("hubWestGateSceneName").stringValue = "CustomGate";

            serialized.ApplyModifiedPropertiesWithoutUndo();
            serialized.Update();

            Assert.That(
                serialized.FindProperty("hubWestGateScene").FindPropertyRelative("sceneName").stringValue,
                Is.EqualTo("CustomGate"));

            Object.DestroyImmediate(host);
        }

        private static void SetBookend(SerializedObject serialized, string sceneField, string legacyField, string sceneName)
        {
            var scene = serialized.FindProperty(sceneField);
            scene.FindPropertyRelative("sceneName").stringValue = string.Empty;
            scene.FindPropertyRelative("assetGuid").stringValue = string.Empty;
            serialized.FindProperty(legacyField).stringValue = sceneName;
        }
    }
}
