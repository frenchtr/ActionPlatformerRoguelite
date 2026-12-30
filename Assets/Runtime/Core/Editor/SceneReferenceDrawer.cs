using System;
using System.IO;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Infrastructure.Core;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using TravisRFrench.ActionPlatformerRoguelite.Core;

namespace TravisRFrench.ActionPlatformerRoguelite.Editor.Core
{
    [CustomPropertyDrawer(typeof(SceneReference))]
    public sealed class SceneReferenceDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            SyncCachedName(property);

            var sceneNameProperty = property.FindPropertyRelative("sceneName");
            var assetGuidProperty = property.FindPropertyRelative("assetGuid");
            var showMixed = property.hasMultipleDifferentValues;
            var field = new ObjectField(property.displayName)
            {
                objectType = typeof(SceneAsset),
                allowSceneObjects = false,
                value = showMixed
                    ? null
                    : SceneReferenceAssets.Resolve(assetGuidProperty.stringValue, sceneNameProperty.stringValue),
                showMixedValue = showMixed,
                tooltip = property.tooltip,
            };
            field.SetEnabled(property.editable);

            var warning = new HelpBox(string.Empty, HelpBoxMessageType.Warning);
            RefreshWarning(warning, property);

            field.RegisterValueChangedCallback(change =>
            {
                Assign(property, change.newValue as SceneAsset);
                RefreshWarning(warning, property);
            });

            var root = new VisualElement();
            root.Add(field);
            root.Add(warning);
            return root;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            EditorGUI.BeginProperty(position, label, property);
            SyncCachedName(property);

            var warning = WarningFor(property);
            var fieldRect = new Rect(position.x, position.y, position.width, EditorGUIUtility.singleLineHeight);
            var sceneNameProperty = property.FindPropertyRelative("sceneName");
            var assetGuidProperty = property.FindPropertyRelative("assetGuid");
            var showMixed = property.hasMultipleDifferentValues;

            EditorGUI.BeginChangeCheck();
            SceneAsset picked;
            using (new EditorGUI.DisabledScope(!property.editable))
            {
                EditorGUI.showMixedValue = showMixed;
                try
                {
                    var current = showMixed || sceneNameProperty == null || assetGuidProperty == null
                        ? null
                        : SceneReferenceAssets.Resolve(assetGuidProperty.stringValue, sceneNameProperty.stringValue);
                    picked = EditorGUI.ObjectField(fieldRect, label, current, typeof(SceneAsset), false) as SceneAsset;
                }
                finally
                {
                    EditorGUI.showMixedValue = false;
                }
            }

            if (EditorGUI.EndChangeCheck())
            {
                Assign(property, picked);
            }

            if (!string.IsNullOrEmpty(warning))
            {
                var helpRect = new Rect(
                    position.x,
                    fieldRect.yMax + EditorGUIUtility.standardVerticalSpacing,
                    position.width,
                    HelpHeight(warning, position.width));
                EditorGUI.HelpBox(helpRect, warning, MessageType.Warning);
            }

            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var height = EditorGUIUtility.singleLineHeight;
            var warning = WarningFor(property);
            if (string.IsNullOrEmpty(warning))
            {
                return height;
            }

            return height + EditorGUIUtility.standardVerticalSpacing + HelpHeight(warning, EditorGUIUtility.currentViewWidth);
        }

        private static void SyncCachedName(SerializedProperty property)
        {
            if (property.hasMultipleDifferentValues)
            {
                return;
            }

            var sceneNameProperty = property.FindPropertyRelative("sceneName");
            var assetGuidProperty = property.FindPropertyRelative("assetGuid");
            if (sceneNameProperty == null || assetGuidProperty == null)
            {
                return;
            }

            var scene = SceneReferenceAssets.ResolveByGuid(assetGuidProperty.stringValue);
            if (scene == null || !SceneReferenceAssets.TryDescribe(scene, out var sceneName, out var assetGuid))
            {
                return;
            }

            if (sceneNameProperty.stringValue == sceneName && assetGuidProperty.stringValue == assetGuid)
            {
                return;
            }

            sceneNameProperty.stringValue = sceneName;
            assetGuidProperty.stringValue = assetGuid;
            property.serializedObject.ApplyModifiedProperties();
        }

        private static void Assign(SerializedProperty property, SceneAsset scene)
        {
            var sceneNameProperty = property.FindPropertyRelative("sceneName");
            var assetGuidProperty = property.FindPropertyRelative("assetGuid");
            if (sceneNameProperty == null || assetGuidProperty == null)
            {
                return;
            }

            SceneReferenceAssets.TryDescribe(scene, out var sceneName, out var assetGuid);
            if (sceneNameProperty.stringValue == sceneName && assetGuidProperty.stringValue == assetGuid)
            {
                return;
            }

            sceneNameProperty.stringValue = sceneName;
            assetGuidProperty.stringValue = assetGuid;
            property.serializedObject.ApplyModifiedProperties();
        }

        private static void RefreshWarning(HelpBox warning, SerializedProperty property)
        {
            var message = WarningFor(property);
            var visible = !string.IsNullOrEmpty(message);
            warning.text = message ?? string.Empty;
            warning.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static string WarningFor(SerializedProperty property)
        {
            var sceneNameProperty = property.FindPropertyRelative("sceneName");
            var assetGuidProperty = property.FindPropertyRelative("assetGuid");
            if (sceneNameProperty == null || assetGuidProperty == null)
            {
                return null;
            }

            return SceneReferenceAssets.GetWarning(
                sceneNameProperty.stringValue,
                assetGuidProperty.stringValue,
                property.hasMultipleDifferentValues);
        }

        private static float HelpHeight(string warning, float width)
        {
            return EditorStyles.helpBox.CalcHeight(new GUIContent(warning), width);
        }
    }

    public static class SceneReferenceAssets
    {
        public static bool TryDescribe(SceneAsset scene, out string sceneName, out string assetGuid)
        {
            if (scene == null)
            {
                sceneName = string.Empty;
                assetGuid = string.Empty;
                return false;
            }

            var path = AssetDatabase.GetAssetPath(scene);
            if (string.IsNullOrEmpty(path))
            {
                sceneName = string.Empty;
                assetGuid = string.Empty;
                return false;
            }

            sceneName = Path.GetFileNameWithoutExtension(path);
            assetGuid = AssetDatabase.AssetPathToGUID(path);
            return sceneName.Length > 0 && assetGuid.Length > 0;
        }

        public static SceneAsset Resolve(string assetGuid, string sceneName)
        {
            var byGuid = ResolveByGuid(assetGuid);
            if (byGuid != null)
            {
                return byGuid;
            }

            return ResolveByName(sceneName);
        }

        internal static SceneAsset ResolveByGuid(string assetGuid)
        {
            if (string.IsNullOrEmpty(assetGuid))
            {
                return null;
            }

            var path = AssetDatabase.GUIDToAssetPath(assetGuid);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            return AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        }

        internal static string GetWarning(string sceneName, string assetGuid, bool hasMultipleDifferentValues)
        {
            if (hasMultipleDifferentValues)
            {
                return null;
            }

            var resolved = Resolve(assetGuid, sceneName);
            if (resolved == null)
            {
                if (string.IsNullOrEmpty(sceneName) && string.IsNullOrEmpty(assetGuid))
                {
                    return null;
                }

                var label = string.IsNullOrEmpty(sceneName) ? assetGuid : sceneName;
                return $"Scene '{label}' could not be found. The saved name is still used at runtime.";
            }

            if (IsEnabledInBuildSettings(resolved))
            {
                return null;
            }

            TryDescribe(resolved, out var resolvedName, out _);
            var displayName = string.IsNullOrEmpty(resolvedName) ? sceneName : resolvedName;
            return $"Scene '{displayName}' is not in Build Settings. Additive loads will fail until it is enabled.";
        }

        private static SceneAsset ResolveByName(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return null;
            }

            var guids = AssetDatabase.FindAssets("t:SceneAsset");
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!string.Equals(Path.GetFileNameWithoutExtension(path), sceneName, StringComparison.Ordinal))
                {
                    continue;
                }

                var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                if (scene != null)
                {
                    return scene;
                }
            }

            return null;
        }

        private static bool IsEnabledInBuildSettings(SceneAsset scene)
        {
            var path = AssetDatabase.GetAssetPath(scene);
            if (string.IsNullOrEmpty(path))
            {
                return false;
            }

            var scenes = EditorBuildSettings.scenes;
            for (var i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].enabled && string.Equals(scenes[i].path, path, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
