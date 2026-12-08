#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Room;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.AgentScripts
{
    /// <summary>
    /// Builds the Crypt Gallery whitebox: ProBuilder atoms, the Horde room prefab, and the scene.
    /// Parents sit on the ground. Child meshes are offset so a drop at y = 0 already lands the solid.
    /// </summary>
    public static class BuildCryptGallery
    {
        private const string AtomsDir = "Assets/Runtime/Kitbash/Atoms";
        private const string RoomPrefabPath = "Assets/Runtime/Kitbash/Rooms/CryptGallery.prefab";
        private const string ScenePath = "Assets/Scenes/Gameplay/Rooms/CryptGallery.unity";
        private const string FloorPrefabPath = AtomsDir + "/Floor_20x2x22.prefab";
        private const string BackWallPrefabPath = AtomsDir + "/Wall_WestEast_20x20x2.prefab";
        private const string MaterialGuid = "c22777d6e868e4f2fb421913386b154e";
        private const string EnemyPrefabPath = "Assets/Runtime/Enemy/PatrolSlashEnemy.prefab";
        private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
        private const string PlayerServicePath = "Assets/Runtime/PlayerCharacter/Player Service.asset";

        private const float ZMin = -10f;
        private const float ZMax = 12f;
        private const float Depth = 22f;
        private const float ZCenter = 1f;

        private static readonly float[] ShellX = { -30f, -10f, 10f, 30f };

        [MenuItem("Action Roguelite/Build Crypt Gallery")]
        public static void Build()
        {
            var log = new StringBuilder();
            var material = LoadMaterial();
            Directory.CreateDirectory(AtomsDir);
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/Scenes");

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var gate = SaveAtom(GateWall(material));
            var soffit = SaveAtom(Soffit(material));
            var upperCourse = SaveAtom(BackWallCourse(material));
            var landing = SaveAtom(Platform("Platform_Landing_10x2x22", 10f, 6f, 2f, material));
            var upperLanding = SaveAtom(Platform("Platform_UpperLanding_8x1x22", 8f, 10f, 1f, material));
            var perch = SaveAtom(Platform("Platform_Perch_6x2x22", 6f, 8f, 2f, material));
            var choir = SaveAtom(Platform("Platform_Choir_6x2x22", 6f, 6f, 2f, material));
            var step = SaveAtom(Platform("Platform_Step_4x2x22", 4f, 8f, 2f, material));
            var highStep = SaveAtom(Platform("Platform_HighStep_4x1x22", 4f, 10f, 1f, material));
            var doorNook = SaveAtom(Platform("Platform_DoorNook_8x2x22", 8f, 16f, 2f, material));
            var vaultFloor = SaveAtom(Platform("Platform_VaultFloor_4x2x22", 4f, 16f, 2f, material));
            var rampWest = SaveAtom(Extruded("Ramp_West_12x6", new[]
            {
                new Vector2(0f, 0f), new Vector2(12f, 0f), new Vector2(12f, 6f),
            }, material));
            var rampEast = SaveAtom(Extruded("Ramp_East_6x6", new[]
            {
                new Vector2(0f, 0f), new Vector2(-6f, 0f), new Vector2(-6f, 6f),
            }, material));
            var rampPit = SaveAtom(Extruded("Ramp_Pit_12x6", new[]
            {
                new Vector2(0f, 0f), new Vector2(12f, 5f), new Vector2(12f, 6f),
            }, material));
            var rampDoor = SaveAtom(Extruded("Ramp_Door_12x6", new[]
            {
                new Vector2(0f, 10f), new Vector2(-12f, 16f), new Vector2(-12f, 15f), new Vector2(0f, 9f),
            }, material));
            var rampVault = SaveAtom(Extruded("Ramp_Vault_4x6", new[]
            {
                new Vector2(0f, 10f), new Vector2(4f, 16f), new Vector2(4f, 15f), new Vector2(0f, 9f),
            }, material));
            var ceiling = SaveAtom(Extruded("Ceiling_Vault_80x28x22", VaultProfile(), material));

            var room = AssembleRoom(
                gate, soffit, upperCourse, landing, upperLanding, perch, choir, step, highStep,
                doorNook, vaultFloor, rampWest, rampEast, rampPit, rampDoor, rampVault, ceiling);
            PrefabUtility.SaveAsPrefabAsset(room, RoomPrefabPath);
            Object.DestroyImmediate(room);
            log.AppendLine($"Built {RoomPrefabPath}");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "CryptGallery";
            var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RoomPrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(roomPrefab, scene);
            instance.name = "CryptGallery";
            instance.transform.position = Vector3.zero;
            EditorSceneManager.SaveScene(scene, ScenePath);
            log.AppendLine($"Built {ScenePath}");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            AddBuildScene(log);
            AssetDatabase.SaveAssets();
            Debug.Log(log.ToString());
        }

        private static GameObject AssembleRoom(
            GameObject gate,
            GameObject soffit,
            GameObject upperCourse,
            GameObject landing,
            GameObject upperLanding,
            GameObject perch,
            GameObject choir,
            GameObject step,
            GameObject highStep,
            GameObject doorNook,
            GameObject vaultFloor,
            GameObject rampWest,
            GameObject rampEast,
            GameObject rampPit,
            GameObject rampDoor,
            GameObject rampVault,
            GameObject ceiling)
        {
            var root = new GameObject("CryptGallery");
            var module = root.AddComponent<LevelModule>();
            var room = root.AddComponent<Room>();

            var previous = Coupler(root.transform, "PreviousRoom", new Vector3(-42f, 0f, 0f));
            var next = Coupler(root.transform, "NextRoom", new Vector3(42f, 0f, 0f));
            var moduleSo = new SerializedObject(module);
            moduleSo.FindProperty("previous").objectReferenceValue = previous;
            moduleSo.FindProperty("next").objectReferenceValue = next;
            moduleSo.ApplyModifiedPropertiesWithoutUndo();

            var enter = TriggerVolume(root.transform, "EnterTrigger", new Vector3(0f, 15f, ZCenter), new Vector3(80f, 30f, 18f));
            var approach = TriggerVolume(root.transform, "ApproachTrigger", new Vector3(0f, 16f, ZCenter), new Vector3(96f, 36f, 24f));

            var roomSo = new SerializedObject(room);
            roomSo.FindProperty("roomType").enumValueIndex = (int)RoomType.Horde;
            roomSo.FindProperty("roomId").stringValue = "CryptGallery";
            roomSo.FindProperty("levelModule").objectReferenceValue = module;
            roomSo.FindProperty("enterTrigger").objectReferenceValue = enter;
            roomSo.FindProperty("approachTrigger").objectReferenceValue = approach;
            roomSo.FindProperty("signalBus").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
            roomSo.ApplyModifiedPropertiesWithoutUndo();

            var geometry = new GameObject("Geometry").transform;
            geometry.SetParent(root.transform, false);

            var floor = LoadPrefab(FloorPrefabPath);
            var backWall = LoadPrefab(BackWallPrefabPath);
            foreach (var x in ShellX)
            {
                Place(floor, geometry, x);
                Place(backWall, geometry, x);
                Place(upperCourse, geometry, x);
            }

            Place(gate, geometry, -42f);
            Place(gate, geometry, 42f, -1f);
            Place(soffit, geometry, -42f);
            Place(soffit, geometry, 42f, -1f);
            Place(rampWest, geometry, -34f);
            Place(landing, geometry, -22f);
            Place(upperLanding, geometry, -20f);
            Place(perch, geometry, -12f);
            Place(rampPit, geometry, 6f);
            Place(choir, geometry, 18f);
            Place(step, geometry, 24f);
            Place(highStep, geometry, 28f);
            Place(rampEast, geometry, 34f);
            Place(doorNook, geometry, -40f);
            Place(rampDoor, geometry, -20f);
            Place(rampVault, geometry, 32f);
            Place(vaultFloor, geometry, 36f);
            Place(ceiling, geometry, 0f);

            Marker(root.transform, "GateWest", new Vector3(-41f, 1.5f, 0f));
            Marker(root.transform, "GateEast", new Vector3(41f, 1.5f, 0f));
            Marker(root.transform, "Pit", new Vector3(0f, 0f, 0f));
            Marker(root.transform, "Nook", new Vector3(-18f, 0f, 0f));
            Marker(root.transform, "Crypt", new Vector3(21f, 0f, 0f));
            Marker(root.transform, "Perch", new Vector3(-9f, 8f, 0f));
            Marker(root.transform, "Choir", new Vector3(21f, 6f, 0f));
            Marker(root.transform, "DoorNook", new Vector3(-36f, 16f, 0f));
            Marker(root.transform, "Vault", new Vector3(38f, 16f, 0f));

            WireWaves(root, room);
            return root;
        }

        private static void WireWaves(GameObject root, Room room)
        {
            var directorGo = new GameObject("RoomWaveDirector");
            directorGo.transform.SetParent(root.transform, false);
            var director = directorGo.AddComponent<RoomWaveDirector>();

            var spawns = new[]
            {
                Spawn(directorGo.transform, "Spawn_Nook", new Vector3(-18f, 0f, 0f)),
                Spawn(directorGo.transform, "Spawn_Landing", new Vector3(-17f, 6f, 0f)),
                Spawn(directorGo.transform, "Spawn_Perch", new Vector3(-9f, 8f, 0f)),
                Spawn(directorGo.transform, "Spawn_Choir", new Vector3(20.5f, 6f, 0f)),
                Spawn(directorGo.transform, "Spawn_DoorNook", new Vector3(-36.5f, 16f, 0f)),
                Spawn(directorGo.transform, "Spawn_Vault", new Vector3(38.4f, 16f, 0f)),
            };

            var so = new SerializedObject(director);
            so.FindProperty("roomId").stringValue = "CryptGallery";
            so.FindProperty("room").objectReferenceValue = room;
            so.FindProperty("enemyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyPrefabPath);
            so.FindProperty("signalBus").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
            so.FindProperty("playerService").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ScriptablePlayerService>(PlayerServicePath);
            so.FindProperty("startOnEnable").boolValue = false;
            so.FindProperty("beginOnRoomEnter").boolValue = true;
            var points = so.FindProperty("spawnPoints");
            points.arraySize = spawns.Length;
            for (var i = 0; i < spawns.Length; i++)
            {
                points.GetArrayElementAtIndex(i).objectReferenceValue = spawns[i];
            }

            // Six points cap a wave at 60% = 3, so the largest wave still leaves points empty.
            var waves = so.FindProperty("waves");
            waves.arraySize = 3;
            SetWave(waves, 0, 2, 0.5f);
            SetWave(waves, 1, 3, 1f);
            SetWave(waves, 2, 3, 1.25f);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetWave(SerializedProperty waves, int index, int count, float delay)
        {
            var wave = waves.GetArrayElementAtIndex(index);
            wave.FindPropertyRelative("Count").intValue = count;
            wave.FindPropertyRelative("DelayBeforeSpawn").floatValue = delay;
        }

        private static Transform Spawn(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<EnemySpawnPoint>();
            return go.transform;
        }

        private static Coupler Coupler(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            return go.AddComponent<Coupler>();
        }

        private static Trigger TriggerVolume(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            return go.AddComponent<Trigger>();
        }

        private static void Marker(Transform parent, string name, Vector3 position)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
        }

        private static void Place(GameObject prefab, Transform parent, float x, float scaleX = 1f)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = new Vector3(x, 0f, 0f);
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = new Vector3(scaleX, 1f, 1f);
        }

        /// <summary>
        /// End wall from the outer face inward (+X). A sill carries the walk surface from y = -2 to 0
        /// so the coupler at the outer face sits on the floor. The opening is y = 0..3.
        /// The east instance flips scale.x so the solid points into the room without mirroring Z.
        /// </summary>
        private static GameObject GateWall(Material material)
        {
            var root = new GameObject("Wall_Gate_2x28x22");
            Box(root.transform, "Sill", new Vector3(2f, 2f, Depth), new Vector3(1f, -1f, ZCenter), material);
            Box(root.transform, "Wall", new Vector3(2f, 25f, Depth), new Vector3(1f, 15.5f, ZCenter), material);
            return root;
        }

        private static GameObject Soffit(Material material)
        {
            var root = new GameObject("Soffit_6x2x22");
            Box(root.transform, "Mesh", new Vector3(6f, 2f, Depth), new Vector3(5f, 4f, ZCenter), material);
            return root;
        }

        private static GameObject BackWallCourse(Material material)
        {
            var root = new GameObject("Wall_WestEast_20x8x2");
            Box(root.transform, "Mesh", new Vector3(20f, 8f, 2f), new Vector3(0f, 24f, 11f), material);
            return root;
        }

        private static GameObject Platform(string name, float width, float top, float thickness, Material material)
        {
            var root = new GameObject(name);
            var center = new Vector3(width * 0.5f, top - (thickness * 0.5f), ZCenter);
            Box(root.transform, "Mesh", new Vector3(width, thickness, Depth), center, material);
            return root;
        }

        private static GameObject Extruded(string name, Vector2[] profile, Material material)
        {
            var root = new GameObject(name);
            var mesh = CreateExtrusion(profile, ZMin, ZMax);
            mesh.gameObject.name = "Mesh";
            mesh.transform.SetParent(root.transform, false);
            OrientOutward(mesh);
            Finish(mesh, material);
            return root;
        }

        private static Vector2[] VaultProfile()
        {
            return new[]
            {
                new Vector2(-42f, 22f),
                new Vector2(-40f, 22f),
                new Vector2(-22f, 28f),
                new Vector2(22f, 28f),
                new Vector2(40f, 22f),
                new Vector2(42f, 22f),
                new Vector2(42f, 24f),
                new Vector2(40f, 24f),
                new Vector2(22f, 30f),
                new Vector2(-22f, 30f),
                new Vector2(-40f, 24f),
                new Vector2(-42f, 24f),
            };
        }

        private static void Box(Transform parent, string name, Vector3 size, Vector3 center, Material material)
        {
            var mesh = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            mesh.gameObject.name = name;
            mesh.transform.SetParent(parent, false);
            mesh.transform.localPosition = center;
            mesh.transform.localRotation = Quaternion.identity;
            Finish(mesh, material);
        }

        private static ProBuilderMesh CreateExtrusion(Vector2[] profile, float z0, float z1)
        {
            var count = profile.Length;
            var positions = new List<Vector3>(count * 2);
            for (var i = 0; i < count; i++)
            {
                positions.Add(new Vector3(profile[i].x, profile[i].y, z0));
            }

            for (var i = 0; i < count; i++)
            {
                positions.Add(new Vector3(profile[i].x, profile[i].y, z1));
            }

            var faces = new List<Face>
            {
                new Face(Fan(count, 0, reverse: true)),
                new Face(Fan(count, count, reverse: false)),
            };
            for (var i = 0; i < count; i++)
            {
                var j = (i + 1) % count;
                var a = i;
                var b = j;
                var c = count + j;
                var d = count + i;
                faces.Add(new Face(new[] { a, b, c, a, c, d }));
            }

            return ProBuilderMesh.Create(positions, faces);
        }

        private static int[] Fan(int count, int offset, bool reverse)
        {
            var indices = new List<int>((count - 2) * 3);
            for (var i = 1; i < count - 1; i++)
            {
                if (reverse)
                {
                    indices.Add(offset);
                    indices.Add(offset + i + 1);
                    indices.Add(offset + i);
                }
                else
                {
                    indices.Add(offset);
                    indices.Add(offset + i);
                    indices.Add(offset + i + 1);
                }
            }

            return indices.ToArray();
        }

        private static void OrientOutward(ProBuilderMesh mesh)
        {
            var positions = mesh.positions;
            var center = Vector3.zero;
            for (var i = 0; i < positions.Count; i++)
            {
                center += positions[i];
            }

            center /= positions.Count;
            foreach (var face in mesh.faces)
            {
                var indexes = face.indexes;
                var a = positions[indexes[0]];
                var b = positions[indexes[1]];
                var c = positions[indexes[2]];
                var normal = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(normal, ((a + b + c) / 3f) - center) < 0f)
                {
                    face.Reverse();
                }
            }
        }

        private static void Finish(ProBuilderMesh mesh, Material material)
        {
            mesh.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (mesh.GetComponent<MeshCollider>() == null)
            {
                mesh.gameObject.AddComponent<MeshCollider>();
            }

            mesh.ToMesh();
            mesh.Refresh();
        }

        private static GameObject SaveAtom(GameObject root)
        {
            var path = $"{AtomsDir}/{root.name}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static GameObject LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                throw new FileNotFoundException($"Missing kitbash atom at {path}");
            }

            return prefab;
        }

        private static Material LoadMaterial()
        {
            var path = AssetDatabase.GUIDToAssetPath(MaterialGuid);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                throw new FileNotFoundException($"Missing ProBuilder material {MaterialGuid}");
            }

            return material;
        }

        private static void AddBuildScene(StringBuilder log)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (var i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path != ScenePath)
                {
                    continue;
                }

                var existing = scenes[i];
                existing.enabled = true;
                scenes[i] = existing;
                EditorBuildSettings.scenes = scenes.ToArray();
                log.AppendLine($"EditorBuildSettings already includes {ScenePath}");
                return;
            }

            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            log.AppendLine($"EditorBuildSettings includes {ScenePath}");
        }
    }
}
#endif
