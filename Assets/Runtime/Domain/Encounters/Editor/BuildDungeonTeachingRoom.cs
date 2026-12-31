using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using RoomShell = TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Room;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Combat
{
    /// <summary>
    /// Dungeon teaching horde.
    /// Experience: the first fight, three melee enemies in an enclosed dungeon chamber, then leave east.
    /// Encounter type: horde.
    /// Restrictions: same PolygonDungeon shell, doors, and coupler span as Rest. No set dressing.
    /// </summary>
    public static class BuildDungeonTeachingRoom
    {
        private const string RestPrefabPath = "Assets/Runtime/Content/Rooms/Environments/Rest.prefab";
        private const string TeachingPrefabPath = "Assets/Runtime/Content/Rooms/Environments/TeachingHorde.prefab";
        private const string GameplayScenePath = "Assets/Scenes/Gameplay/Rooms/TeachingHorde.unity";

        private const string SignalBusGuid = "c96a6d90602823a428fda4f52769b95d";
        private const string PlayerServiceGuid = "e7cb5cf3ed594ba493f313afe823280d";
        private const string SpawnTableGuid = "a6b7c8d9e0f14789a0b1c2d3e4f50617";
        private const string MeleeFormationGuid = "f6a7b8c9d0e14f2a3b4c5d6e7f8091a2";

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
                rest.name = TeachingWaveConfig.RoomId;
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
                serializedRoom.FindProperty("roomId").stringValue = TeachingWaveConfig.RoomId;
                serializedRoom.ApplyModifiedPropertiesWithoutUndo();

                var spawnCount = CreateWaveDirector(rest, room);
                if (WaveSpawnLayout.ResolveCount(TeachingWaveConfig.EnemyCount, spawnCount)
                    != TeachingWaveConfig.EnemyCount)
                {
                    return "fail teaching spawn count " + spawnCount;
                }

                var saved = PrefabUtility.SaveAsPrefabAsset(rest, TeachingPrefabPath);
                if (saved == null)
                {
                    return "fail SaveAsPrefabAsset " + TeachingPrefabPath;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rest);
            }

            WriteThinScene();
            AssetDatabase.SaveAssets();
            return "ok prefab=" + TeachingPrefabPath + " scene=" + GameplayScenePath;
        }

        private static int CreateWaveDirector(GameObject root, RoomShell room)
        {
            var directorObject = new GameObject("RoomWaveDirector");
            directorObject.transform.SetParent(root.transform, false);

            var pointsRoot = new GameObject("WaveSpawnPoints");
            pointsRoot.transform.SetParent(directorObject.transform, false);
            var points = PlaceSpawnPoints(pointsRoot.transform);
            if (points.Length == 0)
            {
                return 0;
            }

            var director = directorObject.AddComponent<RoomWaveDirector>();
            var serialized = new SerializedObject(director);
            serialized.FindProperty("roomId").stringValue = TeachingWaveConfig.RoomId;
            serialized.FindProperty("room").objectReferenceValue = room;
            serialized.FindProperty("startOnEnable").boolValue = false;
            serialized.FindProperty("beginOnRoomEnter").boolValue = true;
            serialized.FindProperty("endlessMode").boolValue = false;
            serialized.FindProperty("maximumBudget").intValue = TeachingWaveConfig.EnemyCount;
            serialized.FindProperty("telegraphSeconds").floatValue = 2.5f;

            if (!AssignAsset(serialized, "spawnTable", SpawnTableGuid)
                || !AssignAsset(serialized, "signalBus", SignalBusGuid)
                || !AssignAsset(serialized, "playerService", PlayerServiceGuid))
            {
                return 0;
            }

            var formation = AssetDatabase.LoadAssetAtPath<Formation>(
                AssetDatabase.GUIDToAssetPath(MeleeFormationGuid));
            if (formation == null)
            {
                return 0;
            }

            var formations = serialized.FindProperty("formations");
            formations.arraySize = 1;
            formations.GetArrayElementAtIndex(0).objectReferenceValue = formation;

            var spawnPoints = serialized.FindProperty("spawnPoints");
            spawnPoints.arraySize = points.Length;
            for (var i = 0; i < points.Length; i++)
            {
                spawnPoints.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return points.Length;
        }

        // Six points so a wave of three still fits under the 60% spawn cap.
        private static Transform[] PlaceSpawnPoints(Transform parent)
        {
            var xs = new[] { -10f, -6f, -2f, 2f, 6f, 10f };
            var points = new Transform[xs.Length];
            for (var i = 0; i < xs.Length; i++)
            {
                var point = new GameObject("Spawn_" + i);
                point.transform.SetParent(parent, false);
                point.transform.localPosition = new Vector3(xs[i], 0f, -1f);
                point.transform.localRotation = Quaternion.identity;
                point.AddComponent<EnemySpawnPoint>();
                points[i] = point.transform;
            }

            return points;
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
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TeachingPrefabPath);
            if (prefab == null)
            {
                throw new System.InvalidOperationException("Missing prefab " + TeachingPrefabPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = TeachingWaveConfig.RoomId;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (!EditorSceneManager.SaveScene(scene, GameplayScenePath))
            {
                throw new System.InvalidOperationException("Failed to save " + GameplayScenePath);
            }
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
