using UnityEditor;
using UnityEngine;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    [CustomPropertyDrawer(typeof(IndicatorInfo))]
    public class IndicatorInfoDrawer : PropertyDrawer
    {
        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
            => EditorGUIUtility.singleLineHeight * 3.0f + 10.0f;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            using (new EditorGUI.PropertyScope(position, label, property))
            {
                var typeRect = new Rect(position.x + 2, position.y, 90, EditorGUIUtility.singleLineHeight);
                var indicatorRect = new Rect(position.x + 2, position.y + EditorGUIUtility.singleLineHeight + 5, position.width - 5, EditorGUIUtility.singleLineHeight);
                var settingsRect = new Rect(position.x + 2, position.y + EditorGUIUtility.singleLineHeight * 2 + 7.5f, position.width - 5, EditorGUIUtility.singleLineHeight);

                EditorGUI.PropertyField(
                    typeRect,
                    property.FindPropertyRelative("type"),
                    new GUIContent("", "Change this indicator's type"));
                // These references are owned by the controller. Reassigning only
                // one of them can make type replacement delete the wrong object.
                using (new EditorGUI.DisabledScope(true))
                {
                    EditorGUI.PropertyField(indicatorRect, property.FindPropertyRelative("indicator"), GUIContent.none);
                    EditorGUI.PropertyField(settingsRect, property.FindPropertyRelative("settings"), GUIContent.none);
                }
            }
        }
    }
}
