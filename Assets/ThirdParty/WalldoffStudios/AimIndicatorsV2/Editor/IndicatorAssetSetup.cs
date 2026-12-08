using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WalldoffStudios.AimIndicatorsV2.Editor
{
    /// <summary>
    /// Configures project-owned data that cannot be included in a package, then
    /// repairs missing obstacle references in the currently loaded scenes.
    /// </summary>
    public static class IndicatorAssetSetup
    {
        public const string ObstacleLayerName = "Obstacles";
        public const string SetupMenuRoot =
            "Tools/Walldoff Studios/Aim Indicators V2/Setup Asset/";

        private const string SetupMenuPath =
            SetupMenuRoot + "Configure Obstacles Layer";
        private const string TagManagerPath = "ProjectSettings/TagManager.asset";
        private const string DemoObstacleMaterialGuid =
            "175a554d8ac74ccb8954fcf01675f8d3";

        // The packaged demo serializes its obstacle objects and masks at index 6.
        // Prefer that empty slot so a fresh import needs no scene rewrite.
        private const int PreferredObstacleLayer = 6;
        private const int FirstUserLayer = 6;

        [MenuItem(SetupMenuPath, false, 0)]
        public static void ConfigureObstacleLayer()
        {
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Configure Aim Indicator Obstacles");

            int obstacleLayer = FindOrCreateObstacleLayer(out bool layerCreated);
            if (obstacleLayer < 0)
            {
                Undo.CollapseUndoOperations(undoGroup);
                EditorUtility.DisplayDialog(
                    "Aim Indicators V2 Setup",
                    $"Could not configure the '{ObstacleLayerName}' layer. " +
                    "See the Console for details.",
                    "OK");
                return;
            }

            Material demoObstacleMaterial = LoadDemoObstacleMaterial();
            int configuredObjects = 0;
            int configuredMasks = 0;
            int changedScenes = 0;

            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded == false || EditorSceneManager.IsPreviewScene(scene))
                    continue;

                bool sceneChanged = ConfigureScene(
                    scene,
                    obstacleLayer,
                    demoObstacleMaterial,
                    ref configuredObjects,
                    ref configuredMasks);
                if (sceneChanged)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    changedScenes++;
                }
            }

            Undo.CollapseUndoOperations(undoGroup);

            string layerStatus = layerCreated
                ? $"Added '{ObstacleLayerName}' as layer {obstacleLayer}."
                : $"'{ObstacleLayerName}' already exists as layer {obstacleLayer}.";
            string message =
                $"Aim Indicators V2 setup complete. {layerStatus} " +
                $"Configured {configuredObjects} obstacle object(s) and " +
                $"{configuredMasks} missing obstacle mask(s) in the loaded scenes.";

            if (changedScenes > 0)
                message += $" Save the {changedScenes} modified scene(s) to keep those changes.";

            Debug.Log(message);
            EditorUtility.DisplayDialog("Aim Indicators V2 Setup", message, "OK");
        }

        [MenuItem(SetupMenuPath, true)]
        private static bool ValidateConfigureObstacleLayer()
        {
            return EditorApplication.isPlayingOrWillChangePlaymode == false;
        }

        private static int FindOrCreateObstacleLayer(out bool layerCreated)
        {
            layerCreated = false;
            UnityEngine.Object[] tagManagerAssets =
                AssetDatabase.LoadAllAssetsAtPath(TagManagerPath);
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                Debug.LogError(
                    $"Aim Indicators V2 could not load {TagManagerPath}.");
                return -1;
            }

            UnityEngine.Object tagManagerAsset = tagManagerAssets[0];
            var tagManager = new SerializedObject(tagManagerAsset);
            tagManager.Update();
            SerializedProperty layers = tagManager.FindProperty("layers");
            if (layers == null)
            {
                Debug.LogError(
                    "Aim Indicators V2 could not find the layer list in TagManager.asset.");
                return -1;
            }

            int caseInsensitiveMatch = -1;
            for (int i = 0; i < layers.arraySize; i++)
            {
                string layerName = layers.GetArrayElementAtIndex(i).stringValue;
                if (string.Equals(
                        layerName,
                        ObstacleLayerName,
                        StringComparison.Ordinal))
                {
                    return i;
                }

                if (caseInsensitiveMatch < 0 && string.Equals(
                        layerName,
                        ObstacleLayerName,
                        StringComparison.OrdinalIgnoreCase))
                {
                    caseInsensitiveMatch = i;
                }
            }

            if (caseInsensitiveMatch >= 0)
            {
                Undo.RecordObject(tagManagerAsset, "Configure Aim Indicator Obstacles");
                layers.GetArrayElementAtIndex(caseInsensitiveMatch).stringValue =
                    ObstacleLayerName;
                tagManager.ApplyModifiedProperties();
                EditorUtility.SetDirty(tagManagerAsset);
                AssetDatabase.SaveAssetIfDirty(tagManagerAsset);
                return caseInsensitiveMatch;
            }

            int availableLayer = FindAvailableLayer(layers);
            if (availableLayer < 0)
            {
                Debug.LogError(
                    $"Aim Indicators V2 could not add '{ObstacleLayerName}' because " +
                    "all user layer slots are occupied.");
                return -1;
            }

            Undo.RecordObject(tagManagerAsset, "Configure Aim Indicator Obstacles");
            layers.GetArrayElementAtIndex(availableLayer).stringValue =
                ObstacleLayerName;
            tagManager.ApplyModifiedProperties();
            EditorUtility.SetDirty(tagManagerAsset);
            AssetDatabase.SaveAssetIfDirty(tagManagerAsset);
            layerCreated = true;
            return availableLayer;
        }

        private static int FindAvailableLayer(SerializedProperty layers)
        {
            if (PreferredObstacleLayer < layers.arraySize &&
                string.IsNullOrEmpty(
                    layers.GetArrayElementAtIndex(PreferredObstacleLayer).stringValue))
            {
                return PreferredObstacleLayer;
            }

            for (int i = FirstUserLayer; i < layers.arraySize; i++)
            {
                if (string.IsNullOrEmpty(
                        layers.GetArrayElementAtIndex(i).stringValue))
                {
                    return i;
                }
            }

            return -1;
        }

        internal static bool ConfigureScene(
            Scene scene,
            int obstacleLayer,
            Material demoObstacleMaterial,
            ref int configuredObjects,
            ref int configuredMasks)
        {
            var obstacleObjects = new HashSet<GameObject>();
            bool containsDemoObstacles = false;
            GameObject[] roots = scene.GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] transforms =
                    roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < transforms.Length; j++)
                {
                    Transform current = transforms[j];
                    if (string.Equals(
                            current.name,
                            ObstacleLayerName,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        CollectColliderObjects(current, obstacleObjects);
                    }
                    else if (LooksLikeUnassignedObstacle(current.gameObject))
                    {
                        obstacleObjects.Add(current.gameObject);
                    }
                }

                if (demoObstacleMaterial == null) continue;

                // Material identity also finds the demo's feature-example walls,
                // which intentionally live outside its "Obstacles" hierarchy.
                Renderer[] renderers =
                    roots[i].GetComponentsInChildren<Renderer>(true);
                for (int j = 0; j < renderers.Length; j++)
                {
                    Renderer renderer = renderers[j];
                    if (UsesMaterial(renderer, demoObstacleMaterial) == false) continue;

                    containsDemoObstacles = true;
                    CollectColliderObjects(renderer.transform, obstacleObjects);
                }
            }

            bool changed = false;
            foreach (GameObject obstacleObject in obstacleObjects)
            {
                if (obstacleObject == null || obstacleObject.layer == obstacleLayer)
                    continue;

                Undo.RecordObject(obstacleObject, "Set Aim Indicator Obstacle Layer");
                obstacleObject.layer = obstacleLayer;
                PrefabUtility.RecordPrefabInstancePropertyModifications(obstacleObject);
                EditorUtility.SetDirty(obstacleObject);
                configuredObjects++;
                changed = true;
            }

            int obstacleBit = 1 << obstacleLayer;
            int preferredObstacleBit = 1 << PreferredObstacleLayer;
            for (int i = 0; i < roots.Length; i++)
            {
                IndicatorSettings[] settings =
                    roots[i].GetComponentsInChildren<IndicatorSettings>(true);
                for (int j = 0; j < settings.Length; j++)
                {
                    IndicatorSettings current = settings[j];
                    int currentMask = current.ObstacleMask.value;
                    int updatedMask = currentMask;

                    if (currentMask == 0)
                    {
                        updatedMask = obstacleBit;
                    }
                    else if (containsDemoObstacles &&
                             obstacleLayer != PreferredObstacleLayer &&
                             currentMask == preferredObstacleBit)
                    {
                        updatedMask = obstacleBit;
                    }

                    if (updatedMask == currentMask) continue;

                    Undo.RecordObject(current, "Set Aim Indicator Obstacle Mask");
                    current.ObstacleMask = updatedMask;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(current);
                    EditorUtility.SetDirty(current);
                    configuredMasks++;
                    changed = true;
                }
            }

            return changed;
        }

        private static void CollectColliderObjects(
            Transform root,
            HashSet<GameObject> obstacleObjects)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
                obstacleObjects.Add(colliders[i].gameObject);

            Collider2D[] colliders2D =
                root.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < colliders2D.Length; i++)
                obstacleObjects.Add(colliders2D[i].gameObject);
        }

        private static bool LooksLikeUnassignedObstacle(GameObject gameObject)
        {
            if (gameObject.layer != 0 &&
                string.IsNullOrEmpty(LayerMask.LayerToName(gameObject.layer)) == false)
            {
                return false;
            }

            if (gameObject.GetComponent<Collider>() == null &&
                gameObject.GetComponent<Collider2D>() == null)
            {
                return false;
            }

            string objectName = gameObject.name;
            return objectName.IndexOf("obstacle", StringComparison.OrdinalIgnoreCase) >= 0 &&
                   objectName.IndexOf(
                       "not an obstacle",
                       StringComparison.OrdinalIgnoreCase) < 0;
        }

        private static Material LoadDemoObstacleMaterial()
        {
            string path = AssetDatabase.GUIDToAssetPath(DemoObstacleMaterialGuid);
            return string.IsNullOrEmpty(path)
                ? null
                : AssetDatabase.LoadAssetAtPath<Material>(path);
        }

        private static bool UsesMaterial(Renderer renderer, Material material)
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i] == material) return true;
            }

            return false;
        }
    }
}
