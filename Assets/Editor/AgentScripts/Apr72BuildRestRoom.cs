#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rest;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.AgentScripts
{
    /// <summary>
    /// APR-72: kitbash Rest room from Room_60x20x22 + scene-added RestHealInteractable,
    /// create default room-sequence recipe, wire RunController, register build settings.
    /// </summary>
    public static class Apr72BuildRestRoom
    {
        private const string RoomsDir = "Assets/Scenes/Gameplay/Rooms";
        private const string RestScenePath = RoomsDir + "/Rest.unity";
        private const string RoomPrefabPath = "Assets/Runtime/Kitbash/Rooms/Room_60x20x22.prefab";
        private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string InputGatePath = "Assets/Runtime/PlayerCharacter/Gameplay Input Gate.asset";
        private const string RecipePath = "Assets/Runtime/Run/Resources/DefaultRunRoomSequenceRecipe.asset";
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
        private const string HubScenePath = "Assets/Scenes/Hub.unity";

        public static void Build()
        {
            var log = new StringBuilder();
            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomPrefabPath);
            if (roomPrefab == null)
            {
                throw new System.InvalidOperationException($"Missing room prefab at {RoomPrefabPath}");
            }

            BuildRestScene(roomPrefab, log);
            EnsureRecipeAsset(log);
            UpdateBuildSettings(log);
            WireRunController(log);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(log.ToString());
        }

        private static void BuildRestScene(GameObject roomPrefab, StringBuilder log)
        {
            Directory.CreateDirectory(RoomsDir);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "Rest";

            var root = (GameObject)PrefabUtility.InstantiatePrefab(roomPrefab, scene);
            root.name = "Rest";
            root.transform.position = Vector3.zero;

            var room = root.GetComponent<Room>() ?? root.GetComponentInChildren<Room>();
            if (room == null)
            {
                throw new System.InvalidOperationException("Room prefab is missing Room component.");
            }

            room.Configure(RoomType.Rest, "Rest");
            var roomSo = new SerializedObject(room);
            roomSo.FindProperty("roomType").enumValueIndex = (int)RoomType.Rest;
            roomSo.FindProperty("roomId").stringValue = "Rest";
            roomSo.ApplyModifiedPropertiesWithoutUndo();

            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            var signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
            var inputGate = AssetDatabase.LoadAssetAtPath<GameplayInputGate>(InputGatePath);

            var restObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            restObject.name = "RestObject";
            restObject.transform.SetParent(root.transform, false);
            restObject.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            restObject.transform.localScale = new Vector3(2f, 1f, 1f);
            Object.DestroyImmediate(restObject.GetComponent<Collider>());
            var box = restObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.2f, 1.2f, 1.2f);

            var interactable = restObject.AddComponent<RestHealInteractable>();
            SetField(interactable, "actions", actions);
            SetField(interactable, "signalBus", signalBus);
            SetField(interactable, "inputGate", inputGate);
            SetField(interactable, "promptLabel", "[E] Rest");

            PrefabUtility.RecordPrefabInstancePropertyModifications(root);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, RestScenePath);
            log.AppendLine($"Built {RestScenePath} (Room_60x20x22 + RestObject overrides).");
        }

        private static void EnsureRecipeAsset(StringBuilder log)
        {
            var recipe = AssetDatabase.LoadAssetAtPath<RunRoomSequenceRecipe>(RecipePath);
            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<RunRoomSequenceRecipe>();
                AssetDatabase.CreateAsset(recipe, RecipePath);
                log.AppendLine($"Created {RecipePath}");
            }

            recipe.SetMidRoomCount(30);
            recipe.SetBookendScenes("Hub", "Gate", "Boss");
            recipe.SetMidRoomPools(new[]
            {
                new RunRoomTypePool(
                    RoomType.Horde,
                    52f,
                    "TeachingHorde",
                    "Combat_01",
                    "Combat_02",
                    "Combat_03",
                    "Combat_04",
                    "Combat_05"),
                new RunRoomTypePool(RoomType.Elite, 10f, "Elite"),
                new RunRoomTypePool(RoomType.Shop, 14f, "Shop"),
                new RunRoomTypePool(RoomType.Rest, 24f, "Rest"),
            });
            EditorUtility.SetDirty(recipe);
            log.AppendLine($"Configured recipe midRoomCount={recipe.MidRoomCount}");
        }

        private static void UpdateBuildSettings(StringBuilder log)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            EnsureBuildScene(scenes, GameplayScenePath);
            EnsureBuildScene(scenes, HubScenePath);
            EnsureBuildScene(scenes, $"{RoomsDir}/Gate.unity");
            EnsureBuildScene(scenes, $"{RoomsDir}/TeachingHorde.unity");
            EnsureBuildScene(scenes, $"{RoomsDir}/Combat_01.unity");
            EnsureBuildScene(scenes, $"{RoomsDir}/Combat_02.unity");
            EnsureBuildScene(scenes, $"{RoomsDir}/Elite.unity");
            EnsureBuildScene(scenes, $"{RoomsDir}/Shop.unity");
            EnsureBuildScene(scenes, RestScenePath);
            EnsureBuildScene(scenes, $"{RoomsDir}/Combat_03.unity");
            EnsureBuildScene(scenes, $"{RoomsDir}/Combat_04.unity");
            EnsureBuildScene(scenes, $"{RoomsDir}/Combat_05.unity");
            EnsureBuildScene(scenes, $"{RoomsDir}/Boss.unity");
            EditorBuildSettings.scenes = scenes.ToArray();
            log.AppendLine("EditorBuildSettings includes Rest.unity");
        }

        private static void EnsureBuildScene(List<EditorBuildSettingsScene> scenes, string path)
        {
            for (var i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == path)
                {
                    var existing = scenes[i];
                    existing.enabled = true;
                    scenes[i] = existing;
                    return;
                }
            }

            if (!File.Exists(path))
            {
                return;
            }

            scenes.Add(new EditorBuildSettingsScene(path, true));
        }

        private static void WireRunController(StringBuilder log)
        {
            if (!File.Exists(GameplayScenePath))
            {
                log.AppendLine("WARN: Gameplay.unity missing.");
                return;
            }

            var recipe = AssetDatabase.LoadAssetAtPath<RunRoomSequenceRecipe>(RecipePath);
            var scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            var controller = Object.FindFirstObjectByType<RunController>();
            if (controller == null)
            {
                log.AppendLine("WARN: RunController missing in Gameplay.unity.");
                return;
            }

            var so = new SerializedObject(controller);
            so.FindProperty("roomSequenceRecipe").objectReferenceValue = recipe;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            log.AppendLine("Wired RunController.roomSequenceRecipe → Default Run Room Sequence Recipe.");
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null)
            {
                throw new System.MissingFieldException(target.GetType().Name, fieldName);
            }

            field.SetValue(target, value);
        }
    }
}
#endif
