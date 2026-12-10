#if UNITY_EDITOR
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Weapon
{
    public static class WirePlayerWeapon
    {
        private const string PlayerPrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";
        private const string WeaponFolder = "Assets/Runtime/Weapon";
        private const string LegacyWeaponPrefabPath = WeaponFolder + "/Weapon.prefab";
        private const string ShortswordPrefabPath = WeaponFolder + "/Shortsword.prefab";
        private const string CleaverPrefabPath = WeaponFolder + "/Cleaver.prefab";
        private const string BowPrefabPath = WeaponFolder + "/Bow.prefab";
        private const string GreatswordPrefabPath = WeaponFolder + "/Greatsword.prefab";
        private const string GreatswordMeshPath =
            "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Weapons/SM_Wep_Greatsword_Straight_01.prefab";
        private const string ShortswordDefinitionPath = "Assets/Runtime/Run/StartingWeapons/Shortsword.asset";
        private const string CleaverDefinitionPath = "Assets/Runtime/Run/StartingWeapons/Cleaver.asset";
        private const string BowDefinitionPath = "Assets/Runtime/Run/StartingWeapons/Bow.asset";
        private const string GreatswordDefinitionPath = "Assets/Runtime/Run/StartingWeapons/Greatsword.asset";
        private const string BowClipPath =
            "Assets/ThirdParty/ExplosiveLLC/Knight Warrior Mecanim Animation Pack/Animations/Knight@RangeAttack1.FBX";
        private const string BowMeshPath = WeaponFolder + "/Bow/weapon-bow.obj";
        private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";

        [MenuItem("APR/Agent/Wire Player Weapon")]
        public static void Create()
        {
            Run();
        }

        public static void Run()
        {
            var bus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
            var shortsword = SaveWeaponPrefab("Shortsword", WeaponProfile.Shortsword, ShortswordPrefabPath, bus);
            var cleaver = SaveWeaponPrefab("Cleaver", WeaponProfile.Cleaver, CleaverPrefabPath, bus);
            var greatsword = SaveGreatswordPrefab(bus);
            AssignPrefab(ShortswordDefinitionPath, shortsword);
            AssignPrefab(CleaverDefinitionPath, cleaver);
            AssignPrefab(GreatswordDefinitionPath, greatsword);

            var player = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var weapons = player.transform.Find("Weapons");
                if (weapons == null)
                {
                    var go = new GameObject("Weapons");
                    go.transform.SetParent(player.transform, false);
                    weapons = go.transform;
                }

                for (var i = weapons.childCount - 1; i >= 0; i--)
                {
                    Object.DestroyImmediate(weapons.GetChild(i).gameObject);
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(shortsword, weapons);
                instance.name = shortsword.name;
                var ability = instance.GetComponent<Ability>()
                    ?? instance.GetComponentInChildren<Ability>(true);
                ability?.AutoBindFromSiblings();

                var module = player.GetComponent<WeaponModule>();
                if (module == null)
                {
                    module = player.AddComponent<WeaponModule>();
                }

                var moduleObject = new SerializedObject(module);
                moduleObject.FindProperty("ability").objectReferenceValue = ability;
                moduleObject.FindProperty("weaponsRoot").objectReferenceValue = weapons;
                moduleObject.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
                Debug.Log("[WirePlayerWeapon] Player prefab wired to Shortsword.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(LegacyWeaponPrefabPath) != null)
            {
                AssetDatabase.DeleteAsset(LegacyWeaponPrefabPath);
            }

            SaveBow();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Rewrites the bow prefab in the same shape as the melee weapons:
        /// defense on the root, the cast on a child. Does not touch the player.
        /// </summary>
        public static void SaveBow()
        {
            var bus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
            var root = new GameObject("Bow");
            WeaponCast.ApplyBow(root);
            var shot = root.transform.Find(WeaponCast.ShotChildName);
            var shake = shot.GetComponent<ImpactShakeEffect>();
            if (shake != null)
            {
                shake.SignalBus = bus;
            }

            var audio = shot.GetComponent<BowFeedbackAudio>();
            audio.DrawCue = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Bow Draw.asset");
            audio.ReleaseCue = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Bow Release.asset");
            audio.ImpactCue = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Bow Impact.asset");
            audio.SurfaceCue = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Audio/Cues/Bow Surface.asset");
            var serializedAudio = new SerializedObject(audio);
            serializedAudio.FindProperty("audioService").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ScriptableAudioService>(
                    "Assets/Runtime/Audio/Scriptable Audio Service.asset");
            serializedAudio.ApplyModifiedPropertiesWithoutUndo();

            var presentation = shot.GetComponent<BowPresentation>();
            var serializedPresentation = new SerializedObject(presentation);
            serializedPresentation.FindProperty("looseClip").objectReferenceValue = LoadClip("RangeAttack1");
            serializedPresentation.ApplyModifiedPropertiesWithoutUndo();

            shot.GetComponent<BowHeldProps>().Mesh = LoadMesh();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BowPrefabPath);
            Object.DestroyImmediate(root);
            AssignPrefab(BowDefinitionPath, prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[WirePlayerWeapon] Bow prefab rebuilt.");
        }

        private static AnimationClip LoadClip(string clipName)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(BowClipPath);
            for (var i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && clip.name == clipName)
                {
                    return clip;
                }
            }

            Debug.LogWarning($"[WirePlayerWeapon] Missing clip {clipName} at {BowClipPath}.");
            return null;
        }

        private static Mesh LoadMesh()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(BowMeshPath);
            for (var i = 0; i < assets.Length; i++)
            {
                if (assets[i] is Mesh mesh && mesh.vertexCount > 50)
                {
                    return mesh;
                }
            }

            Debug.LogWarning($"[WirePlayerWeapon] Missing bow mesh at {BowMeshPath}.");
            return null;
        }

        /// <summary>
        /// Stamps the greatsword prefab and points its starting-weapon definition at it.
        /// Leaves the shortsword, cleaver, and player prefabs alone.
        /// </summary>
        public static void StampGreatsword()
        {
            var bus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
            var greatsword = SaveGreatswordPrefab(bus);
            AssignPrefab(GreatswordDefinitionPath, greatsword);
            AssetDatabase.SaveAssets();
        }

        private static GameObject SaveGreatswordPrefab(ScriptableSignalBus bus)
        {
            var root = new GameObject("Greatsword");
            try
            {
                WeaponCast.ApplyProfile(root, WeaponProfile.Greatsword);
                var shake = root.GetComponentInChildren<ImpactShakeEffect>(true);
                if (shake != null)
                {
                    shake.SignalBus = bus;
                }

                AssignSwingAudio(root);
                var props = root.GetComponent<GreatswordHeldProps>() ?? root.AddComponent<GreatswordHeldProps>();
                var mesh = AssetDatabase.LoadAssetAtPath<GameObject>(GreatswordMeshPath);
                var serialized = new SerializedObject(props);
                serialized.FindProperty("meshPrefab").objectReferenceValue = mesh;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return PrefabUtility.SaveAsPrefabAsset(root, GreatswordPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static GameObject SaveWeaponPrefab(
            string name,
            WeaponProfile profile,
            string path,
            ScriptableSignalBus bus)
        {
            var root = new GameObject(name);
            WeaponCast.ApplyProfile(root, profile);
            var shake = root.GetComponentInChildren<ImpactShakeEffect>(true);
            if (shake != null)
            {
                shake.SignalBus = bus;
            }

            AssignSwingAudio(root);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AssignSwingAudio(GameObject root)
        {
            var feedback = root.GetComponentInChildren<SwingFeedback>(true);
            if (feedback == null)
            {
                return;
            }

            feedback.AudioService = AssetDatabase.LoadAssetAtPath<ScriptableAudioService>(
                "Assets/Runtime/Audio/Scriptable Audio Service.asset");
            feedback.SwingCue = AssetDatabase.LoadAssetAtPath<SoundCue>(
                "Assets/Runtime/Audio/Cues/Player Swing.asset");
            feedback.DashSwingCue = AssetDatabase.LoadAssetAtPath<SoundCue>(
                "Assets/Runtime/Audio/Cues/Player Dash Swing.asset");
            feedback.HitCue = AssetDatabase.LoadAssetAtPath<SoundCue>(
                "Assets/Runtime/Audio/Cues/Hit Confirm.asset");
            feedback.RiposteCue = AssetDatabase.LoadAssetAtPath<SoundCue>(
                "Assets/Runtime/Audio/Cues/Player Riposte.asset");
        }

        private static void AssignPrefab(string definitionPath, GameObject prefab)
        {
            var definition = AssetDatabase.LoadAssetAtPath<StartingWeaponDefinition>(definitionPath);
            if (definition == null)
            {
                Debug.LogWarning($"[WirePlayerWeapon] Missing definition at {definitionPath}.");
                return;
            }

            var serialized = new SerializedObject(definition);
            serialized.FindProperty("prefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }
    }
}
#endif
