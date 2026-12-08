using UnityEditor;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    [CustomEditor(typeof(IndicatorController))]
    public class IndicatorControllerEditor : UnityEditor.Editor
    {
        private IndicatorController indicatorController;

        private SerializedProperty indicatorInfos;
        private SerializedProperty indicatorVisuals;

        private static readonly IndicatorType[] MaterialTypes =
        {
            IndicatorType.CONE,
            IndicatorType.LINE,
            IndicatorType.PARABOLIC,
            IndicatorType.TARGET,
            IndicatorType.CURVED
        };

        private readonly Color inspectorBackground = new Color(0.07f, 0.16f, 0.2f);

        private void OnEnable()
        {
            Undo.undoRedoPerformed += OnUndoRedo;
            indicatorInfos = serializedObject.FindProperty("indicatorInfos");
            indicatorVisuals = serializedObject.FindProperty("indicatorVisuals");

            indicatorController = target as IndicatorController;

            if (indicatorController != null)
            {
                indicatorController.CollectChildIndicators();
            }

            if (Application.isPlaying == false)
            {
                CollectMaterials();
            }
        }

        private void OnDisable() => Undo.undoRedoPerformed -= OnUndoRedo;

        private void OnUndoRedo()
        {
            if (indicatorController == null) return;
            indicatorController.CollectChildIndicators();
            serializedObject.Update();
            Repaint();
        }

        // Use package-owned defaults instead of creating files in the consuming
        // project's Assets folder merely because the inspector was opened.
        private void CollectMaterials()
        {
            var provider = new DefaultIndicatorMaterialProvider();
            Material[] indicatorMats = new Material[MaterialTypes.Length];
            for (int i = 0; i < MaterialTypes.Length; i++)
            {
                indicatorMats[i] = provider.GetMaterial(MaterialTypes[i]);
            }
            indicatorController.SetMaterialReferences(indicatorMats);
        }

        public override void OnInspectorGUI()
        {
            indicatorController = target as IndicatorController;
            if (indicatorController == null) return;

            serializedObject.Update();

            var screenRect = GUILayoutUtility.GetRect(1, 1);
            var vertRect = EditorGUILayout.BeginVertical();
            EditorGUI.DrawRect(new Rect(screenRect.x - 18, screenRect.y - 5, screenRect.width + 25, vertRect.height + 18), inspectorBackground);

            EditorGUI.BeginChangeCheck();

            EditorGUILayout.Space(10);

            Show(indicatorInfos);

            EditorGUILayout.Space(10);

            using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.PropertyField(indicatorVisuals, new GUIContent("Visuals"));
            }

            EditorGUILayout.Space(5);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Add indicator", "adds a new cone indicator with standard settings")))
                {
                    serializedObject.ApplyModifiedProperties();
                    indicatorController.AddIndicator();
                    serializedObject.Update();
                    EditorUtility.SetDirty(target);
                }

                if (GUILayout.Button(new GUIContent("Remove all", "Deletes every registered indicator without touching unrelated children")))
                {
                    serializedObject.ApplyModifiedProperties();
                    indicatorController.RemoveAllIndicators();
                    serializedObject.Update();
                    EditorUtility.SetDirty(target);
                }
            }

            if (EditorGUI.EndChangeCheck())
            {
                serializedObject.ApplyModifiedProperties();
                indicatorController.SetCorrectIndicatorType();
                serializedObject.Update();
                EditorUtility.SetDirty(indicatorController);
            }
            EditorGUILayout.EndVertical();
        }

        private void Show(SerializedProperty array)
        {
            indicatorController.ChildTransformDeleted();
            serializedObject.Update();

            for (int i = 0; i < array.arraySize; i++)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField(
                            IndicatorNodeConfig.GetDefaultName(
                                indicatorController.GetCurrentType(i)),
                            EditorStyles.boldLabel);
                        GUILayout.FlexibleSpace();

                        if (GUILayout.Button(new GUIContent("Duplicate", "Duplicate indicator"), GUILayout.Width(75.0f)))
                        {
                            serializedObject.ApplyModifiedProperties();
                            indicatorController.DuplicateIndicator(i);
                            serializedObject.Update();
                            EditorUtility.SetDirty(target);
                            break;
                        }
                        if (GUILayout.Button(new GUIContent("Remove", "Remove indicator"), GUILayout.Width(65.0f)))
                        {
                            serializedObject.ApplyModifiedProperties();
                            indicatorController.RemoveIndicator(i);
                            serializedObject.Update();
                            EditorUtility.SetDirty(target);
                            break;
                        }
                    }

                    var prop = array.GetArrayElementAtIndex(i);
                    EditorGUILayout.PropertyField(prop);
                }
                EditorGUILayout.Space(7.0f);
            }
        }

    }
}
