using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Elite;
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
    /// Dungeon elite and boss chambers.
    /// Experience: an elite squad, or the boss, in an enclosed dungeon room, then leave east.
    /// Encounter type: elite, boss.
    /// Restrictions: same PolygonDungeon shell, doors, and coupler span as Rest. No set dressing.
    /// </summary>
    public static class BuildDungeonEncounterRooms
    {
        private const string RestPrefabPath = "Assets/Runtime/Content/Rooms/Environments/Rest.prefab";
        private const string ElitePrefabPath = "Assets/Runtime/Content/Rooms/Environments/Elite.prefab";
        private const string BossPrefabPath = "Assets/Runtime/Content/Rooms/Environments/Boss.prefab";
        private const string BossActorPath = "Assets/Runtime/Content/Encounters/Boss/Boss.prefab";
        private const string EliteScenePath = "Assets/Scenes/Gameplay/Rooms/Elite.unity";
        private const string BossScenePath = "Assets/Scenes/Gameplay/Rooms/Boss.unity";

        private const string SignalBusGuid = "c96a6d90602823a428fda4f52769b95d";
        private const string PlayerServiceGuid = "e7cb5cf3ed594ba493f313afe823280d";
        private const string SpawnTableGuid = "a6b7c8d9e0f14789a0b1c2d3e4f50617";
        private const string EliteFormationGuid = "a7b8c9d0e1f24a3b4c5d6e7f8091a2b3";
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
            var elite = BuildElite();
            if (!elite.StartsWith("ok"))
            {
                return elite;
            }

            var boss = BuildBoss();
            if (!boss.StartsWith("ok"))
            {
                return boss;
            }

            AssetDatabase.SaveAssets();
            return "ok elite=" + ElitePrefabPath + " boss=" + BossPrefabPath;
        }

        private static string BuildElite()
        {
            var rest = PrefabUtility.LoadPrefabContents(RestPrefabPath);
            try
            {
                var room = PrepareShell(rest, "Elite", RoomType.Elite);
                if (room == null)
                {
                    return "fail elite shell";
                }

                if (!CreateEliteDirector(rest, room))
                {
                    return "fail elite director";
                }

                if (PrefabUtility.SaveAsPrefabAsset(rest, ElitePrefabPath) == null)
                {
                    return "fail SaveAsPrefabAsset " + ElitePrefabPath;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rest);
            }

            WriteThinScene(ElitePrefabPath, EliteScenePath, "Elite");
            return "ok";
        }

        private static string BuildBoss()
        {
            var rest = PrefabUtility.LoadPrefabContents(RestPrefabPath);
            try
            {
                var room = PrepareShell(rest, "Boss", RoomType.Boss);
                if (room == null)
                {
                    return "fail boss shell";
                }

                if (!PlaceBoss(rest, room))
                {
                    return "fail boss actor";
                }

                if (PrefabUtility.SaveAsPrefabAsset(rest, BossPrefabPath) == null)
                {
                    return "fail SaveAsPrefabAsset " + BossPrefabPath;
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(rest);
            }

            WriteThinScene(BossPrefabPath, BossScenePath, "Boss");
            return "ok";
        }

        private static RoomShell PrepareShell(GameObject rest, string roomId, RoomType roomType)
        {
            rest.name = roomId;
            var light = ReparentChamberLight(rest.transform);
            DestroyChild(rest.transform, "SetDressing");
            DestroyChild(rest.transform, "Campfire");
            if (light == null)
            {
                return null;
            }

            light.localPosition = new Vector3(0f, 4.5f, 2.5f);

            var room = rest.GetComponent<RoomShell>();
            if (room == null)
            {
                return null;
            }

            var serializedRoom = new SerializedObject(room);
            serializedRoom.FindProperty("roomType").intValue = (int)roomType;
            serializedRoom.FindProperty("roomId").stringValue = roomId;
            serializedRoom.ApplyModifiedPropertiesWithoutUndo();
            return room;
        }

        private static bool CreateEliteDirector(GameObject root, RoomShell room)
        {
            var directorObject = new GameObject("EliteEncounter");
            directorObject.transform.SetParent(root.transform, false);
            var points = new[]
            {
                Spawn(directorObject.transform, "EliteSpawn", 0f),
                Spawn(directorObject.transform, "EscortSpawn_0", -4f),
                Spawn(directorObject.transform, "EscortSpawn_1", 4f),
                Spawn(directorObject.transform, "SpareSpawn_0", -2f),
                Spawn(directorObject.transform, "SpareSpawn_1", 2f),
            };

            var director = directorObject.AddComponent<EliteEncounterDirector>();
            var serialized = new SerializedObject(director);
            serialized.FindProperty("room").objectReferenceValue = room;
            serialized.FindProperty("startOnEnable").boolValue = false;
            serialized.FindProperty("beginOnRoomEnter").boolValue = true;
            serialized.FindProperty("maximumBudget").intValue = 0;
            serialized.FindProperty("telegraphSeconds").floatValue = 2.5f;

            if (!AssignAsset(serialized, "spawnTable", SpawnTableGuid)
                || !AssignAsset(serialized, "signalBus", SignalBusGuid)
                || !AssignAsset(serialized, "playerService", PlayerServiceGuid))
            {
                return false;
            }

            var elite = AssetDatabase.LoadAssetAtPath<Formation>(AssetDatabase.GUIDToAssetPath(EliteFormationGuid));
            var melee = AssetDatabase.LoadAssetAtPath<Formation>(AssetDatabase.GUIDToAssetPath(MeleeFormationGuid));
            if (elite == null || melee == null)
            {
                return false;
            }

            var formations = serialized.FindProperty("formations");
            formations.arraySize = 2;
            formations.GetArrayElementAtIndex(0).objectReferenceValue = elite;
            formations.GetArrayElementAtIndex(1).objectReferenceValue = melee;

            var spawnPoints = serialized.FindProperty("spawnPoints");
            spawnPoints.arraySize = points.Length;
            for (var i = 0; i < points.Length; i++)
            {
                spawnPoints.GetArrayElementAtIndex(i).objectReferenceValue = points[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }

        private static Transform Spawn(Transform parent, string name, float x)
        {
            var point = new GameObject(name);
            point.transform.SetParent(parent, false);
            point.transform.localPosition = new Vector3(x, 0f, 0f);
            return point.transform;
        }

        private static bool PlaceBoss(GameObject root, RoomShell room)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(BossActorPath);
            if (prefab == null)
            {
                return false;
            }

            var boss = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            boss.name = "Boss";
            boss.transform.localPosition = new Vector3(12f, 0f, 0f);
            boss.transform.localRotation = Quaternion.identity;

            var activator = boss.GetComponent<BossEncounterActivator>();
            if (activator == null)
            {
                return false;
            }

            var serialized = new SerializedObject(activator);
            serialized.FindProperty("room").objectReferenceValue = room;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return true;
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

        private static void WriteThinScene(string prefabPath, string scenePath, string roomId)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                throw new System.InvalidOperationException("Missing prefab " + prefabPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = roomId;
            instance.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (!EditorSceneManager.SaveScene(scene, scenePath))
            {
                throw new System.InvalidOperationException("Failed to save " + scenePath);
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
