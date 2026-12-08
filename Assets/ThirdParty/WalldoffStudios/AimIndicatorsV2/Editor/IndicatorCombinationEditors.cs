using UnityEditor;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    [CustomEditor(typeof(IndicatorCombinationAsset))]
    public sealed class IndicatorCombinationAssetEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();

            IndicatorCombinationAsset asset = (IndicatorCombinationAsset)target;
            IndicatorCombinationConfig config = asset.Configuration;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(config.name, EditorStyles.boldLabel);
                EditorGUILayout.LabelField(
                    $"{config.indicators.Count} indicator(s) • Config version {config.version}");

                IndicatorCombinationValidationResult validation = config.Validate();
                if (validation.IsValid == false)
                    EditorGUILayout.HelpBox(validation.GetMessage(), MessageType.Error);
                else if (validation.Warnings.Count > 0)
                    EditorGUILayout.HelpBox(validation.GetMessage(), MessageType.Warning);
                else
                    EditorGUILayout.HelpBox("Ready to spawn at runtime.", MessageType.Info);
            }

            if (GUILayout.Button("Copy JSON to Clipboard"))
            {
                EditorGUIUtility.systemCopyBuffer = asset.ToJson(true);
                Debug.Log($"Copied '{config.name}' JSON to the clipboard.", asset);
            }
        }
    }

    [CustomEditor(typeof(IndicatorCombinationSpawner))]
    public sealed class IndicatorCombinationSpawnerEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            DrawDefaultInspector();
            serializedObject.ApplyModifiedProperties();

            var spawner = (IndicatorCombinationSpawner)target;
            EditorGUILayout.Space(6.0f);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("No-code runtime controls", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox(
                    "Assign a Combination Asset or JSON/TXT TextAsset above. Create and " +
                    "edit assets with their serialized Inspector fields, or generate a " +
                    "configuration through the runtime code API. The public Spawn, Show, " +
                    "Hide, AnimateFill, and UpdateAim methods can be connected to any " +
                    "UnityEvent.",
                    MessageType.Info);

                using (new EditorGUI.DisabledScope(Application.isPlaying == false))
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(spawner.IsSpawned ? "Respawn" : "Spawn"))
                        spawner.Spawn();
                    if (GUILayout.Button("Show")) spawner.Show();
                    if (GUILayout.Button("Hide")) spawner.Hide();
                    if (GUILayout.Button("Despawn")) spawner.Despawn();
                }
            }
        }
    }

    [CustomEditor(typeof(IndicatorCombinationInstance))]
    public sealed class IndicatorCombinationInstanceEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            var instance = (IndicatorCombinationInstance)target;
            EditorGUILayout.LabelField(instance.CombinationName, EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"{instance.Count} spawned indicator(s)");

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Show all")) instance.Show();
                if (GUILayout.Button("Hide all")) instance.Hide();
                if (GUILayout.Button("Animate fill")) instance.AnimateFill();
            }

            EditorGUILayout.Space(4.0f);
            EditorGUILayout.HelpBox(
                "This is the live handle created by IndicatorCombinationFactory. " +
                "Children can be customized normally; persist reusable changes in an " +
                "IndicatorCombinationAsset, JSON/TXT config, or code-created config.",
                MessageType.Info);
        }
    }
}
