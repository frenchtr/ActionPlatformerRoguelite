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
        private const string ShortswordDefinitionPath = "Assets/Runtime/Run/StartingWeapons/Shortsword.asset";
        private const string CleaverDefinitionPath = "Assets/Runtime/Run/StartingWeapons/Cleaver.asset";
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
            AssignPrefab(ShortswordDefinitionPath, shortsword);
            AssignPrefab(CleaverDefinitionPath, cleaver);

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

            AssetDatabase.SaveAssets();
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

            var feedback = root.GetComponentInChildren<SwingFeedback>(true);
            if (feedback != null)
            {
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

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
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
