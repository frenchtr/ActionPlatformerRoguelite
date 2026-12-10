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
        private const string StraightswordMeshPath =
            "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Weapons/SM_Wep_Straightsword_01.prefab";
        private const string HeaterShieldMeshPath =
            "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Weapons/SM_Wep_Shield_Heater_01.prefab";
        private const string GreatswordMeshPath =
            "Assets/ThirdParty/Synty/PolygonDungeon/Prefabs/Weapons/SM_Wep_Greatsword_Straight_01.prefab";
        private const string ShortswordDefinitionPath = "Assets/Runtime/Run/StartingWeapons/Shortsword.asset";
        private const string CleaverDefinitionPath = "Assets/Runtime/Run/StartingWeapons/Cleaver.asset";
        private const string BowDefinitionPath = "Assets/Runtime/Run/StartingWeapons/Bow.asset";
        private const string GreatswordDefinitionPath = "Assets/Runtime/Run/StartingWeapons/Greatsword.asset";
        private const string ArcherFolder =
            "Assets/ThirdParty/ExplosiveLLC/Archer Warrior Mecanim Animation Pack";
        private const string BowClipPath = ArcherFolder + "/Animations/Archer@RangeAttack1.FBX";
        private const string BowMoveClipPath = ArcherFolder + "/Animations/Archer@RangeAttack1_Run.FBX";
        private const string BowGripPrefabPath = ArcherFolder + "/Characters/Archer-Bow.FBX";
        private const string BowArrowPrefabPath = ArcherFolder + "/Characters/Archer-Arrow.FBX";
        private static readonly Vector3 BowGripPosition = new(0.006632328f, 0.01782608f, 0.03994131f);
        private static readonly Vector3 BowGripEuler = new(270f, 180f, 0f);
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
                EnsureSlot(player.transform, "WeaponSlot", HeldPropSlotId.Weapon);
                EnsureSlot(player.transform, "ArmorSlot", HeldPropSlotId.Shield);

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
        /// defense and the held-prop loadout on the root, the cast on a child.
        /// The bow mounts in the shield slot. Does not touch the player.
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
            serializedPresentation.FindProperty("looseClip").objectReferenceValue = LoadClip(BowClipPath, "RangeAttack1");
            serializedPresentation.FindProperty("moveClip").objectReferenceValue = LoadClip(BowMoveClipPath, "RangeAttack1_Run");
            serializedPresentation.ApplyModifiedPropertiesWithoutUndo();

            var bowShot = shot.GetComponent<BowShot>();
            var serializedShot = new SerializedObject(bowShot);
            serializedShot.FindProperty("arrowVisual").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(BowArrowPrefabPath);
            serializedShot.ApplyModifiedPropertiesWithoutUndo();

            AssignBowLoadout(root);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, BowPrefabPath);
            Object.DestroyImmediate(root);
            AssignPrefab(BowDefinitionPath, prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[WirePlayerWeapon] Bow prefab rebuilt.");
        }

        private static AnimationClip LoadClip(string path, string clipName)
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (var i = 0; i < assets.Length; i++)
            {
                if (assets[i] is AnimationClip clip && clip.name == clipName)
                {
                    return clip;
                }
            }

            Debug.LogWarning($"[WirePlayerWeapon] Missing clip {clipName} at {path}.");
            return null;
        }

        private static void AssignBowLoadout(GameObject root)
        {
            var loadout = root.GetComponent<HeldPropLoadout>() ?? root.AddComponent<HeldPropLoadout>();
            var serialized = new SerializedObject(loadout);
            var list = serialized.FindProperty("pieces");
            list.arraySize = 1;
            var element = list.GetArrayElementAtIndex(0);
            element.FindPropertyRelative("slot").enumValueIndex = (int)HeldPropSlotId.Shield;
            element.FindPropertyRelative("prefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(BowGripPrefabPath);
            element.FindPropertyRelative("localPosition").vector3Value = BowGripPosition;
            element.FindPropertyRelative("localEulerAngles").vector3Value = BowGripEuler;
            element.FindPropertyRelative("localScale").vector3Value = Vector3.one;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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
                AssignLoadout(root, (HeldPropSlotId.Weapon, GreatswordMeshPath));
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
            AssignLoadout(
                root,
                (HeldPropSlotId.Weapon, StraightswordMeshPath),
                (HeldPropSlotId.Shield, HeaterShieldMeshPath));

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

        private static void EnsureSlot(Transform player, string name, HeldPropSlotId id)
        {
            var slotTransform = player.Find(name);
            if (slotTransform == null)
            {
                Debug.LogWarning($"[WirePlayerWeapon] Player prefab has no {name}.");
                return;
            }

            var slot = slotTransform.GetComponent<HeldPropSlot>() ?? slotTransform.gameObject.AddComponent<HeldPropSlot>();
            var serialized = new SerializedObject(slot);
            serialized.FindProperty("id").enumValueIndex = (int)id;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignLoadout(GameObject root, params (HeldPropSlotId Slot, string Path)[] pieces)
        {
            var loadout = root.GetComponent<HeldPropLoadout>() ?? root.AddComponent<HeldPropLoadout>();
            var serialized = new SerializedObject(loadout);
            var list = serialized.FindProperty("pieces");
            list.arraySize = pieces.Length;
            for (var i = 0; i < pieces.Length; i++)
            {
                var element = list.GetArrayElementAtIndex(i);
                element.FindPropertyRelative("slot").enumValueIndex = (int)pieces[i].Slot;
                element.FindPropertyRelative("prefab").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>(pieces[i].Path);
                element.FindPropertyRelative("localPosition").vector3Value = Vector3.zero;
                element.FindPropertyRelative("localEulerAngles").vector3Value = Vector3.zero;
                element.FindPropertyRelative("localScale").vector3Value = Vector3.one;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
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
