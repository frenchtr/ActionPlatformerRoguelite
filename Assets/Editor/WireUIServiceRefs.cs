using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HubMetaShopEntry;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Offering;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates/assigns the shared UI Service asset on UIRoot and all former UIRoot consumers.
/// </summary>
public static class WireUIServiceRefs
{
    private const string ServicePath = "Assets/Runtime/UI/Framework/UI Service.asset";
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string HubEntryPrefabPath = "Assets/Runtime/UI/HUD/HubMetaShopEntry/HubMetaShopEntry.prefab";
    private const string MetaShopPrefabPath = "Assets/Runtime/UI/Hub/MetaShop/MetaShop.prefab";
    private const string OfferingPrefabPath = "Assets/Runtime/UI/Screens/Offering/OfferingMenu.prefab";
    private const string RunSummaryPrefabPath = "Assets/Runtime/UI/Screens/RunSummary/RunSummaryScreen.prefab";

    private static readonly string[] ScenePaths =
    {
        "Assets/Scenes/Hub.unity",
        "Assets/Scenes/Run.unity",
        "Assets/Scenes/Gameplay.unity",
    };

    public static string Run()
    {
        var service = EnsureServiceAsset();
        WirePrefabComponent<UIRoot>(UiRootPrefabPath, "uiService", service);
        WirePrefabComponent<HubMetaShopEntry>(HubEntryPrefabPath, "uiService", service);
        WirePrefabComponent<MetaShopScreen>(MetaShopPrefabPath, "uiService", service);
        WirePrefabComponent<OfferingScreen>(OfferingPrefabPath, "uiService", service);
        WirePrefabComponent<RunSummaryScreen>(RunSummaryPrefabPath, "uiService", service);

        foreach (var scenePath in ScenePaths)
        {
            WireScene(scenePath, service);
        }

        AssetDatabase.SaveAssets();
        return $"Wired UI Service ({ServicePath}) onto UIRoot + consumers.";
    }

    private static UIService EnsureServiceAsset()
    {
        var existing = AssetDatabase.LoadAssetAtPath<UIService>(ServicePath);
        if (existing != null)
        {
            return existing;
        }

        var created = ScriptableObject.CreateInstance<UIService>();
        AssetDatabase.CreateAsset(created, ServicePath);
        AssetDatabase.SaveAssets();
        return created;
    }

    private static void WirePrefabComponent<T>(string prefabPath, string propertyName, UIService service)
        where T : Component
    {
        var root = PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var components = root.GetComponentsInChildren<T>(true);
            var changed = false;
            foreach (var component in components)
            {
                var so = new SerializedObject(component);
                var prop = so.FindProperty(propertyName);
                if (prop == null)
                {
                    continue;
                }

                if (prop.objectReferenceValue != service)
                {
                    prop.objectReferenceValue = service;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }

                var legacy = so.FindProperty("uiRoot");
                if (legacy != null && legacy.objectReferenceValue != null)
                {
                    legacy.objectReferenceValue = null;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    changed = true;
                }
            }

            if (changed)
            {
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireScene(string scenePath, UIService service)
    {
        if (!System.IO.File.Exists(scenePath))
        {
            return;
        }

        var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var changed = false;

        foreach (var root in Object.FindObjectsByType<UIRoot>(FindObjectsInactive.Include))
        {
            changed |= Assign(root, "uiService", service);
        }

        foreach (var entry in Object.FindObjectsByType<HubMetaShopEntry>(FindObjectsInactive.Include))
        {
            changed |= Assign(entry, "uiService", service);
        }

        foreach (var screen in Object.FindObjectsByType<MetaShopScreen>(FindObjectsInactive.Include))
        {
            changed |= Assign(screen, "uiService", service);
        }

        foreach (var screen in Object.FindObjectsByType<OfferingScreen>(FindObjectsInactive.Include))
        {
            changed |= Assign(screen, "uiService", service);
        }

        foreach (var screen in Object.FindObjectsByType<RunSummaryScreen>(FindObjectsInactive.Include))
        {
            changed |= Assign(screen, "uiService", service);
        }

        foreach (var boss in Object.FindObjectsByType<BossClearFlowBehaviour>(FindObjectsInactive.Include))
        {
            changed |= Assign(boss, "uiService", service);
            ClearLegacy(boss, "uiRoot");
        }

        if (changed)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }

    private static bool Assign(Object target, string propertyName, UIService service)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(propertyName);
        if (prop == null)
        {
            return false;
        }

        if (prop.objectReferenceValue == service)
        {
            return ClearLegacy(target, "uiRoot");
        }

        prop.objectReferenceValue = service;
        so.ApplyModifiedPropertiesWithoutUndo();
        ClearLegacy(target, "uiRoot");
        return true;
    }

    private static bool ClearLegacy(Object target, string propertyName)
    {
        var so = new SerializedObject(target);
        var prop = so.FindProperty(propertyName);
        if (prop == null || prop.objectReferenceValue == null)
        {
            return false;
        }

        prop.objectReferenceValue = null;
        so.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }
}
