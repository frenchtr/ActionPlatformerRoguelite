#if UNITY_EDITOR
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Weapon
{
    public static class WirePlayerWeapon
    {
        private const string PlayerPrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";
        private const string WeaponPrefabPath = "Assets/Runtime/Weapon/Weapon.prefab";

        [MenuItem("APR/Agent/Wire Player Weapon")]
        public static void Create()
        {
            Run();
        }

        public static void Run()
        {
            SaveWeaponPrefab();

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

                var existing = weapons.Find("Weapon");
                if (existing != null)
                {
                    UnityEngine.Object.DestroyImmediate(existing.gameObject);
                }

                var weaponPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WeaponPrefabPath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(weaponPrefab, weapons);
                instance.name = "Weapon";
                var ability = instance.GetComponent<Ability>();
                ability?.AutoBindFromSiblings();

                var module = player.GetComponent<WeaponModule>();
                if (module == null)
                {
                    module = player.AddComponent<WeaponModule>();
                }

                CopyAttackModule(player, instance, module);

                var moduleObject = new SerializedObject(module);
                moduleObject.FindProperty("ability").objectReferenceValue = ability;
                moduleObject.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(player, PlayerPrefabPath);
                Debug.Log("[WirePlayerWeapon] Player prefab wired.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }

        private static void SaveWeaponPrefab()
        {
            var root = new GameObject("Weapon");
            WeaponCast.Populate(root);
            var shake = root.GetComponent<ImpactShakeEffect>();
            if (shake != null)
            {
                shake.SignalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(
                    "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset");
            }

            PrefabUtility.SaveAsPrefabAsset(root, WeaponPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
        }

        private static void CopyAttackModule(GameObject player, GameObject weapon, WeaponModule module)
        {
            MonoBehaviour attack = null;
            var behaviours = player.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                var behaviour = behaviours[i];
                if (behaviour != null && behaviour.GetType().Name == "AttackModule")
                {
                    attack = behaviour;
                    break;
                }
            }

            if (attack == null)
            {
                return;
            }

            var source = new SerializedObject(attack);
            var damage = source.FindProperty("damage").floatValue;
            var active = source.FindProperty("activeDuration").floatValue;
            var recovery = source.FindProperty("recoveryDuration").floatValue;
            var size = source.FindProperty("hitboxSize").vector3Value;
            var forward = source.FindProperty("hitboxForwardOffset").floatValue;
            var height = source.FindProperty("hitboxHeightOffset").floatValue;
            var mask = source.FindProperty("hitMask").intValue;
            var gizmo = source.FindProperty("drawHitboxGizmo").boolValue;
            var swipe = source.FindProperty("swipeFeedback").objectReferenceValue;
            var audio = source.FindProperty("audioService").objectReferenceValue;
            var swingCue = source.FindProperty("swingCue").objectReferenceValue;
            var dashCue = source.FindProperty("dashSwingCue").objectReferenceValue;
            var hitCue = source.FindProperty("hitCue").objectReferenceValue;
            var riposteCue = source.FindProperty("riposteCue").objectReferenceValue;
            var riposte = source.FindProperty("riposteDamageMultiplier").floatValue;

            var effectObject = new SerializedObject(weapon.GetComponent<SwingDamageEffect>());
            effectObject.FindProperty("damage").floatValue = damage;
            effectObject.FindProperty("riposteDamageMultiplier").floatValue = riposte;
            effectObject.ApplyModifiedPropertiesWithoutUndo();

            var windowObject = new SerializedObject(weapon.GetComponent<ActiveWindowDelivery>());
            windowObject.FindProperty("duration").floatValue = active;
            windowObject.ApplyModifiedPropertiesWithoutUndo();

            var recoveryObject = new SerializedObject(weapon.GetComponent<TimedRecovery>());
            recoveryObject.FindProperty("duration").floatValue = recovery;
            recoveryObject.ApplyModifiedPropertiesWithoutUndo();

            var resolverObject = new SerializedObject(weapon.GetComponent<ForwardBoxResolver>());
            resolverObject.FindProperty("hitboxSize").vector3Value = size;
            resolverObject.FindProperty("forwardOffset").floatValue = forward;
            resolverObject.FindProperty("heightOffset").floatValue = height;
            resolverObject.FindProperty("hitMask").intValue = mask;
            resolverObject.FindProperty("drawHitboxGizmo").boolValue = gizmo;
            resolverObject.ApplyModifiedPropertiesWithoutUndo();

            var aimObject = new SerializedObject(weapon.GetComponent<FacingAim>());
            aimObject.FindProperty("heightOffset").floatValue = height;
            aimObject.ApplyModifiedPropertiesWithoutUndo();

            var feedbackObject = new SerializedObject(weapon.GetComponent<SwingFeedback>());
            feedbackObject.FindProperty("swipeFeedback").objectReferenceValue = swipe;
            feedbackObject.FindProperty("audioService").objectReferenceValue = audio;
            feedbackObject.FindProperty("swingCue").objectReferenceValue = swingCue;
            feedbackObject.FindProperty("dashSwingCue").objectReferenceValue = dashCue;
            feedbackObject.FindProperty("hitCue").objectReferenceValue = hitCue;
            feedbackObject.FindProperty("riposteCue").objectReferenceValue = riposteCue;
            feedbackObject.ApplyModifiedPropertiesWithoutUndo();

            var moduleObject = new SerializedObject(module);
            moduleObject.FindProperty("damage").floatValue = damage;
            moduleObject.FindProperty("riposteDamageMultiplier").floatValue = riposte;
            moduleObject.ApplyModifiedPropertiesWithoutUndo();

            UnityEngine.Object.DestroyImmediate(attack);
        }
    }
}
#endif
