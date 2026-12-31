#if UNITY_EDITOR
using TravisRFrench.ActionPlatformerRoguelite.Editor.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Weapons
{
    public static class WirePlayerWeapon
    {
        private const string PlayerPrefabPath = "Assets/Runtime/Content/Players/PlayerCharacter.prefab";
        private const string WeaponFolder = "Assets/Runtime/Content/Weapons";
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
        private const string ShortswordDefinitionPath = "Assets/Runtime/Content/Runs/StartingWeapons/Shortsword.asset";
        private const string CleaverDefinitionPath = "Assets/Runtime/Content/Runs/StartingWeapons/Cleaver.asset";
        private const string BowDefinitionPath = "Assets/Runtime/Content/Runs/StartingWeapons/Bow.asset";
        private const string GreatswordDefinitionPath = "Assets/Runtime/Content/Runs/StartingWeapons/Greatsword.asset";
        private const string ArcherFolder =
            "Assets/ThirdParty/ExplosiveLLC/Archer Warrior Mecanim Animation Pack";
        private const string BowClipPath = ArcherFolder + "/Animations/Archer@RangeAttack1.FBX";
        private const string BowMoveClipPath = ArcherFolder + "/Animations/Archer@RangeAttack1_Run.FBX";
        private const string BowMeshPath =
            "Assets/ThirdParty/Synty/PolygonBowCrossbow/Prefabs/SM_Wep_Rigged_Bow_01.prefab";
        private const string WieldableFolder = WeaponFolder + "/Wieldables";
        private const string StraightswordWieldablePath = WieldableFolder + "/Straightsword.prefab";
        private const string HeaterShieldWieldablePath = WieldableFolder + "/HeaterShield.prefab";
        private const string GreatswordWieldablePath = WieldableFolder + "/Greatsword.prefab";
        private const string BowWieldablePath = WieldableFolder + "/RiggedBow.prefab";
        private const string MeleeEnemyPrefabPath = "Assets/Runtime/Content/Enemies/MeleeEnemy.prefab";
        private const string ElitePrefabPath = "Assets/Runtime/Content/Encounters/Elite/Elite.prefab";
        private const string BowArrowPrefabPath = ArcherFolder + "/Characters/Archer-Arrow.FBX";
        private const string SignalBusPath = "Assets/Runtime/Content/Core/Signals/Scriptable Signal Bus.asset";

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
                EnsureHand(player.transform, "RightHandSlot", "WeaponSlot", HandSide.Right);
                EnsureHand(player.transform, "LeftHandSlot", "ArmorSlot", HandSide.Left);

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
            PlayerAnimatorBuilder.StampStartingWeapons();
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
            audio.DrawCue = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Bow Draw.asset");
            audio.ReleaseCue = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Bow Release.asset");
            audio.ImpactCue = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Bow Impact.asset");
            audio.SurfaceCue = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/Runtime/Content/Audio/Cues/Bow Surface.asset");
            var serializedAudio = new SerializedObject(audio);
            serializedAudio.FindProperty("audioService").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ScriptableAudioService>(
                    "Assets/Runtime/Content/Audio/Scriptable Audio Service.asset");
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
            EnsureWieldables();
            var loadout = root.GetComponent<HeldPropLoadout>() ?? root.AddComponent<HeldPropLoadout>();
            var serialized = new SerializedObject(loadout);
            var list = serialized.FindProperty("pieces");
            list.arraySize = 1;
            var element = list.GetArrayElementAtIndex(0);
            element.FindPropertyRelative("prefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>(BowWieldablePath);
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Builds the wieldable variants, points each weapon loadout at them, and turns the
        /// weapon and armor slots on the player, the melee enemy, and the elite into hands with grip children.
        /// Does not restamp combat numbers.
        /// </summary>
        [MenuItem("APR/Agent/Migrate Hand Slots")]
        public static void MigrateHandSlots()
        {
            EnsureWieldables();
            PatchLoadout(ShortswordPrefabPath, StraightswordWieldablePath, HeaterShieldWieldablePath);
            PatchLoadout(CleaverPrefabPath, StraightswordWieldablePath, HeaterShieldWieldablePath);
            PatchLoadout(GreatswordPrefabPath, GreatswordWieldablePath);
            PatchLoadout(BowPrefabPath, BowWieldablePath);
            MigrateCharacter(PlayerPrefabPath, reparentKnownProps: true);
            MigrateCharacter(MeleeEnemyPrefabPath, reparentKnownProps: false);
            MigrateCharacter(ElitePrefabPath, reparentKnownProps: false);
            AssetDatabase.SaveAssets();
            Debug.Log("[WirePlayerWeapon] Hand slots migrated.");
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
            var weapons = PlayerAnimatorBuilder.ResolveStartingWeapons();
            PlayerAnimatorBuilder.StampWeaponPrefab(
                GreatswordPrefabPath,
                CharacterAnimationParameters.TwoHandedWeapon,
                weapons[2]);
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
                EnsureWieldables();
                AssignLoadout(root, GreatswordWieldablePath);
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
            EnsureWieldables();
            AssignLoadout(root, StraightswordWieldablePath, HeaterShieldWieldablePath);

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
                "Assets/Runtime/Content/Audio/Scriptable Audio Service.asset");
            feedback.SwingCue = AssetDatabase.LoadAssetAtPath<SoundCue>(
                "Assets/Runtime/Content/Audio/Cues/Player Swing.asset");
            feedback.DashSwingCue = AssetDatabase.LoadAssetAtPath<SoundCue>(
                "Assets/Runtime/Content/Audio/Cues/Player Dash Swing.asset");
            feedback.HitCue = AssetDatabase.LoadAssetAtPath<SoundCue>(
                "Assets/Runtime/Content/Audio/Cues/Hit Confirm.asset");
            feedback.RiposteCue = AssetDatabase.LoadAssetAtPath<SoundCue>(
                "Assets/Runtime/Content/Audio/Cues/Player Riposte.asset");
        }

        private static void EnsureHand(Transform player, string name, string legacyName, HandSide hand)
        {
            var slotTransform = player.Find(name) ?? player.Find(legacyName);
            if (slotTransform == null)
            {
                Debug.LogWarning($"[WirePlayerWeapon] No {name} on '{player.name}'.");
                return;
            }

            slotTransform.name = name;
            var slot = slotTransform.GetComponent<HeldPropSlot>() ?? slotTransform.gameObject.AddComponent<HeldPropSlot>();
            slot.SetHand(hand);
            EnsureGrips(slotTransform);
        }

        private static void EnsureWieldables()
        {
            if (!AssetDatabase.IsValidFolder(WieldableFolder))
            {
                AssetDatabase.CreateFolder(WeaponFolder, "Wieldables");
            }

            EnsureWieldable(StraightswordMeshPath, StraightswordWieldablePath, WieldHands.Right, GripClass.Sword, HandSide.Right);
            EnsureWieldable(HeaterShieldMeshPath, HeaterShieldWieldablePath, WieldHands.Left, GripClass.Shield, HandSide.Left);
            EnsureWieldable(GreatswordMeshPath, GreatswordWieldablePath, WieldHands.Both, GripClass.Greatsword, HandSide.Right);
            EnsureWieldable(BowMeshPath, BowWieldablePath, WieldHands.Both, GripClass.Bow, HandSide.Left);
        }

        private static void EnsureWieldable(
            string sourcePath,
            string wieldablePath,
            WieldHands hands,
            GripClass grip,
            HandSide mountHand)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(wieldablePath);
            if (existing == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                if (source == null)
                {
                    Debug.LogWarning($"[WirePlayerWeapon] Missing mesh at {sourcePath}.");
                    return;
                }

                var instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
                instance.AddComponent<Wieldable>().Configure(hands, grip, mountHand);
                PrefabUtility.SaveAsPrefabAsset(instance, wieldablePath);
                Object.DestroyImmediate(instance);
                return;
            }

            var contents = PrefabUtility.LoadPrefabContents(wieldablePath);
            try
            {
                var wieldable = contents.GetComponent<Wieldable>() ?? contents.AddComponent<Wieldable>();
                wieldable.Configure(hands, grip, mountHand);
                PrefabUtility.SaveAsPrefabAsset(contents, wieldablePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        private static void PatchLoadout(string weaponPath, params string[] wieldablePaths)
        {
            var root = PrefabUtility.LoadPrefabContents(weaponPath);
            try
            {
                AssignLoadout(root, wieldablePaths);
                PrefabUtility.SaveAsPrefabAsset(root, weaponPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void MigrateCharacter(string path, bool reparentKnownProps)
        {
            var character = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var right = FindNamed(character.transform, "RightHandSlot") ?? FindNamed(character.transform, "WeaponSlot");
                var left = FindNamed(character.transform, "LeftHandSlot") ?? FindNamed(character.transform, "ArmorSlot");
                if (right != null)
                {
                    right.name = "RightHandSlot";
                    var slot = right.GetComponent<HeldPropSlot>() ?? right.gameObject.AddComponent<HeldPropSlot>();
                    slot.SetHand(HandSide.Right);
                    EnsureGrips(right);
                    if (reparentKnownProps)
                    {
                        ReparentProp(right, "SM_Wep_Straightsword", GripClass.Sword);
                    }
                }

                if (left != null)
                {
                    left.name = "LeftHandSlot";
                    var slot = left.GetComponent<HeldPropSlot>() ?? left.gameObject.AddComponent<HeldPropSlot>();
                    slot.SetHand(HandSide.Left);
                    EnsureGrips(left);
                    if (reparentKnownProps)
                    {
                        ReparentProp(left, "SM_Wep_Shield", GripClass.Shield);
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(character, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(character);
            }
        }

        private static void EnsureGrips(Transform hand)
        {
            var classes = new[] { GripClass.Sword, GripClass.Shield, GripClass.Greatsword, GripClass.Bow };
            for (var i = 0; i < classes.Length; i++)
            {
                if (hand.GetComponent<HeldPropSlot>().FindGrip(classes[i]) != null)
                {
                    continue;
                }

                var gripObject = new GameObject(classes[i].ToString());
                gripObject.transform.SetParent(hand, false);
                gripObject.AddComponent<HandGrip>().SetGrip(classes[i]);
            }
        }

        private static void ReparentProp(Transform hand, string namePrefix, GripClass grip)
        {
            var gripTransform = hand.GetComponent<HeldPropSlot>().FindGrip(grip).transform;
            for (var i = hand.childCount - 1; i >= 0; i--)
            {
                var child = hand.GetChild(i);
                if (child.GetComponent<HandGrip>() != null || !child.name.StartsWith(namePrefix))
                {
                    continue;
                }

                child.SetParent(gripTransform, false);
                child.localPosition = Vector3.zero;
                child.localRotation = Quaternion.identity;
                child.localScale = Vector3.one;
            }
        }

        private static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = FindNamed(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static void AssignLoadout(GameObject root, params string[] wieldablePaths)
        {
            var loadout = root.GetComponent<HeldPropLoadout>() ?? root.AddComponent<HeldPropLoadout>();
            var serialized = new SerializedObject(loadout);
            var list = serialized.FindProperty("pieces");
            list.arraySize = wieldablePaths.Length;
            for (var i = 0; i < wieldablePaths.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("prefab").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>(wieldablePaths[i]);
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
