using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEditor;
using RoomShell = TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Room;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Combat
{
    /// <summary>
    /// Dungeon horde chamber.
    /// Experience: fight a horde in an enclosed dungeon room, then leave east.
    /// Encounter type: horde.
    /// Restrictions: same PolygonDungeon shell, doors, and coupler span as Rest. No set dressing.
    /// </summary>
    public static class BuildDungeonCombatRoom
    {
        private const string RestPrefabPath = "Assets/Runtime/Environments/Rest.prefab";
        private const string CombatPrefabPath = "Assets/Runtime/Environments/Combat_06.prefab";
        private const string GameplayScenePath = "Assets/Scenes/Gameplay/Rooms/Combat_06.unity";
        private const string RoomId = "Combat_06";

        private const string SignalBusGuid = "c96a6d90602823a428fda4f52769b95d";
        private const string PlayerServiceGuid = "e7cb5cf3ed594ba493f313afe823280d";
        private const string SpawnTableGuid = "a6b7c8d9e0f14789a0b1c2d3e4f50617";
        private const string RangedMixFormationGuid = "9f8cd384913194f6c9b0bf86b68711f2";
        private const string BlockerFormationGuid = "b5ace01666e44964ac099183b2b3d9fe";

        private const float SpawnMarginFromDoor = 4f;
        private const float SpawnSpacing = 4f;

        private static readonly float[] SpawnZs = { -5f, -1f, 2.5f };

        public static void Build()
        {
            var report = All();
            Debug.Log(report);
            if (!report.StartsWith("ok"))
            {
                throw new System.InvalidOperationException(report);
            }
        }

        public static string All()
        {
            var rest = PrefabUtility.LoadPrefabContents(RestPrefabPath);
            try
            {
                rest.name = RoomId;
                var light = ReparentChamberLight(rest.transform);
                DestroyChild(rest.transform, "SetDressing");
                DestroyChild(rest.transform, "Campfire");

                if (light == null)
                {
                    return "fail missing chamber light";
                }

                light.localPosition = new Vector3(0f, 4.5f, 2.5f);

                var room = rest.GetComponent<RoomShell>();
                if (room == null)
                {
                    return "fail missing Room on Rest shell";
                }

                var serializedRoom = new SerializedObject(room);
                serializedRoom.FindProperty("roomType").intValue = (int)RoomType.Horde;
                serializedRoom.FindProperty("roomId").stringValue = RoomId;
                serializedRoom.ApplyModifiedPropertiesWithoutUndo();

                var spawnCount = CreateWaveDirector(rest, room);
                if (spawnCount < 1)
                {
                    return "fail wave director wiring";
                }

                var saved = PrefabUtility.SaveAsPrefabAsset(rest, CombatPrefabPath);
                if (saved == null)
                {
                    return "fail SaveAsPrefabAsset " + CombatPrefabPath;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rest);
            }

            WriteThinScene();
            EnsureBuildScene();
            AssetDatabase.SaveAssets();
            return "ok prefab=" + CombatPrefabPath + " scene=" + GameplayScenePath;
        }

        private static int CreateWaveDirector(GameObject root, RoomShell room)
        {
            var directorObject = new GameObject("RoomWaveDirector");
            directorObject.transform.SetParent(root.transform, false);

            var pointsRoot = new GameObject("WaveSpawnPoints");
            pointsRoot.transform.SetParent(directorObject.transform, false);
            var points = PlaceSpawnPoints(root.transform, pointsRoot.transform);
            if (points.Length == 0)
            {
                return 0;
            }

            var director = directorObject.AddComponent<RoomWaveDirector>();
            var serialized = new SerializedObject(director);
            serialized.FindProperty("roomId").stringValue = RoomId;
            serialized.FindProperty("room").objectReferenceValue = room;
            serialized.FindProperty("startOnEnable").boolValue = false;
            serialized.FindProperty("beginOnRoomEnter").boolValue = true;
            serialized.FindProperty("endlessMode").boolValue = false;
            serialized.FindProperty("maximumBudget").intValue = 0;
            serialized.FindProperty("telegraphSeconds").floatValue = 2.5f;

            if (!AssignAsset(serialized, "spawnTable", SpawnTableGuid)
                || !AssignAsset(serialized, "signalBus", SignalBusGuid)
                || !AssignAsset(serialized, "playerService", PlayerServiceGuid))
            {
                return 0;
            }

            var rangedMix = AssetDatabase.LoadAssetAtPath<Formation>(
                AssetDatabase.GUIDToAssetPath(RangedMixFormationGuid));
            var blocker = AssetDatabase.LoadAssetAtPath<Formation>(
                AssetDatabase.GUIDToAssetPath(BlockerFormationGuid));
            if (rangedMix == null || blocker == null)
            {
                return 0;
            }

            // Match the live Combat_02 mix: ranged chaff + required blockers.
            var formations = serialized.FindProperty("formations");
            formations.arraySize = 2;
            formations.GetArrayElementAtIndex(0).objectReferenceValue = rangedMix;
            formations.GetArrayElementAtIndex(1).objectReferenceValue = blocker;

            var spawnPoints = serialized.FindProperty("spawnPoints");
            spawnPoints.arraySize = points.Length;
            for (var i = 0; i < points.Length; i++)
            {
                spawnPoints.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return points.Length;
        }

        private static Transform[] PlaceSpawnPoints(Transform root, Transform parent)
        {
            var west = root.Find("Doors/DoorWest");
            var east = root.Find("Doors/DoorEast");
            if (west == null || east == null)
            {
                return System.Array.Empty<Transform>();
            }

            var westX = root.InverseTransformPoint(west.position).x;
            var eastX = root.InverseTransformPoint(east.position).x;
            var minX = Mathf.Min(westX, eastX) + SpawnMarginFromDoor;
            var maxX = Mathf.Max(westX, eastX) - SpawnMarginFromDoor;
            if (maxX - minX < SpawnSpacing)
            {
                return System.Array.Empty<Transform>();
            }

            var points = new List<Transform>();
            var index = 0;
            for (var zIndex = 0; zIndex < SpawnZs.Length; zIndex++)
            {
                for (var x = minX; x <= maxX + 0.01f; x += SpawnSpacing)
                {
                    var point = new GameObject("Spawn_" + index);
                    point.transform.SetParent(parent, false);
                    point.transform.localPosition = new Vector3(x, 0f, SpawnZs[zIndex]);
                    point.transform.localRotation = Quaternion.identity;
                    point.AddComponent<EnemySpawnPoint>();
                    points.Add(point.transform);
                    index++;
                }
            }

            return points.ToArray();
        }

        private static bool AssignAsset(SerializedObject serialized, string property, string guid)
        {
            var asset = AssetDatabase.LoadAssetAtPath<Object>(AssetDatabase.GUIDToAssetPath(guid));
            if (asset == null)
            {
                return false;
            }

            serialized.FindProperty(property).objectReferenceValue = asset;
            return true;
        }

        private static Transform ReparentChamberLight(Transform root)
        {
            var campfire = root.Find("Campfire");
            if (campfire == null)
            {
                return null;
            }

            var light = campfire.Find("Point Light");
            if (light == null)
            {
                return null;
            }

            light.SetParent(root, true);
            light.name = "ChamberLight";
            return light;
        }

        private static void WriteThinScene()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CombatPrefabPath);
            if (prefab == null)
            {
                throw new System.InvalidOperationException("Missing prefab " + CombatPrefabPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = RoomId;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (!EditorSceneManager.SaveScene(scene, GameplayScenePath))
            {
                throw new System.InvalidOperationException("Failed to save " + GameplayScenePath);
            }
        }

        private static void EnsureBuildScene()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (var i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == GameplayScenePath)
                {
                    if (!scenes[i].enabled)
                    {
                        scenes[i] = new EditorBuildSettingsScene(GameplayScenePath, true);
                        EditorBuildSettings.scenes = scenes.ToArray();
                    }

                    return;
                }
            }

            var insertAt = scenes.Count;
            for (var i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == "Assets/Scenes/Gameplay/Rooms/Combat_05.unity")
                {
                    insertAt = i + 1;
                    break;
                }
            }

            scenes.Insert(insertAt, new EditorBuildSettingsScene(GameplayScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void DestroyChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            if (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
            }
        }
    }
}
