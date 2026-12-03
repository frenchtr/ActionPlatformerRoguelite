#if UNITY_EDITOR
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.AgentScripts
{
    public static class WirePlayerSignaturePulse
    {
        private const string PlayerPrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";
        private const string AbilityPrefabPath = "Assets/Runtime/Ability/SignaturePulse.prefab";
        private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";

        public static void Run()
        {
            CreateSignaturePulsePrefab.Run();

            var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                var caster = root.GetComponent<AbilityCasterModule>();
                if (caster == null)
                {
                    caster = root.AddComponent<AbilityCasterModule>();
                }

                var abilities = root.transform.Find("Abilities");
                if (abilities == null)
                {
                    var go = new GameObject("Abilities");
                    go.transform.SetParent(root.transform, false);
                    abilities = go.transform;
                }

                var existing = abilities.Find("SignaturePulse");
                if (existing != null)
                {
                    Object.DestroyImmediate(existing.gameObject);
                }

                var abilityPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AbilityPrefabPath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(abilityPrefab, abilities);
                instance.name = "SignaturePulse";
                var ability = instance.GetComponent<Ability>();
                ability?.AutoBindFromSiblings();

                var so = new SerializedObject(caster);
                so.FindProperty("ability").objectReferenceValue = ability;
                so.FindProperty("abilitiesRoot").objectReferenceValue = abilities;
                var bus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
                if (bus != null)
                {
                    so.FindProperty("signalBus").objectReferenceValue = bus;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
                Debug.Log("[WirePlayerSignaturePulse] Player prefab wired.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
#endif
