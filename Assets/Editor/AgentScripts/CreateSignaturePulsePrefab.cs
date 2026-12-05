#if UNITY_EDITOR
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using UnityEditor;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.AgentScripts
{
    public static class CreateSignaturePulsePrefab
    {
        private const string Path = "Assets/Runtime/Ability/SignaturePulse.prefab";

        [MenuItem("APR/Agent/Create Signature Pulse Prefab")]
        public static void Create()
        {
            Run();
        }

        public static void Run()
        {
            var root = new GameObject("SignaturePulse");
            var ability = root.AddComponent<Ability>();
            root.AddComponent<PressTrigger>();
            root.AddComponent<CooldownCost>();
            root.AddComponent<ManaCost>();
            var aim = root.AddComponent<SelfAim>();
            aim.Radius = 2.5f;
            aim.HeightOffset = 1f;
            root.AddComponent<SphereAoEResolver>();
            root.AddComponent<InstantDelivery>();
            var damage = root.AddComponent<DamageEffect>();
            damage.Damage = 40f;
            root.AddComponent<PulseFeedbackEffect>();
            ability.AutoBindFromSiblings();

            PrefabUtility.SaveAsPrefabAsset(root, Path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[CreateSignaturePulsePrefab] Wrote {Path}");
        }
    }
}
#endif
