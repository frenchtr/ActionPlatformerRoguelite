using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Wires APR-24 MetaShop + currency HUD into the APR-20 Hub scene, and RunMetaBootstrap
/// onto the Gameplay shell so owned upgrades apply when a run begins.
/// </summary>
public static class WireApr24MetaIntoProgression
{
    private const string HubScenePath = "Assets/Scenes/Hub.unity";
    private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
    private const string MetaShopPrefabPath = "Assets/Runtime/UI/Hub/MetaShop/MetaShop.prefab";
    private const string CurrencyHudPrefabPath = "Assets/Runtime/UI/Hub/HubCurrencyHud.prefab";
    private const string MetaServicePath = "Assets/Runtime/MetaProgression/Meta Progression Service.asset";

    public static string Run()
    {
        var hubResult = WireHub();
        var gameplayResult = WireGameplay();
        return $"{hubResult}; {gameplayResult}";
    }

    private static string WireHub()
    {
        var scene = EditorSceneManager.OpenScene(HubScenePath, OpenSceneMode.Single);

        var canvas = Object.FindAnyObjectByType<Canvas>();
        if (canvas == null)
        {
            var canvasGo = new GameObject(
                "HubMetaUI",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
        }

        // EventSystem lives on Gameplay UIRoot (loaded additively by HubBootstrap).
        var canvasTransform = canvas.transform;
        EditorSceneManager.MoveGameObjectToScene(canvas.gameObject, scene);

        EnsurePrefabChild<MetaShop>(canvasTransform, MetaShopPrefabPath, "MetaShop");
        EnsurePrefabChild<HubCurrencyHud>(canvasTransform, CurrencyHudPrefabPath, "HubCurrencyHud");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return "Hub MetaShop + HubCurrencyHud wired";
    }

    private static string WireGameplay()
    {
        var scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

        var runSystems = GameObject.Find("RunSystems");
        if (runSystems == null)
        {
            runSystems = new GameObject("RunSystems");
            EditorSceneManager.MoveGameObjectToScene(runSystems, scene);
        }

        var bootstrap = Object.FindAnyObjectByType<RunMetaBootstrap>();
        if (bootstrap == null)
        {
            bootstrap = runSystems.AddComponent<RunMetaBootstrap>();
        }

        var metaService = AssetDatabase.LoadAssetAtPath<MetaProgressionService>(MetaServicePath);
        var playerHealth = Object.FindAnyObjectByType<HealthBehaviour>();

        var so = new SerializedObject(bootstrap);
        so.FindProperty("metaProgression").objectReferenceValue = metaService;
        so.FindProperty("player").objectReferenceValue = playerHealth;
        so.ApplyModifiedPropertiesWithoutUndo();

        var runController = Object.FindAnyObjectByType<RunController>();
        if (runController != null)
        {
            var controllerSo = new SerializedObject(runController);
            controllerSo.FindProperty("runMetaBootstrap").objectReferenceValue = bootstrap;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return $"Gameplay RunMetaBootstrap wired (player={(playerHealth != null ? playerHealth.name : "null")})";
    }

    private static void EnsurePrefabChild<T>(Transform parent, string prefabPath, string expectedName)
        where T : Component
    {
        foreach (Transform child in parent)
        {
            if (child.GetComponent<T>() != null || child.name == expectedName)
            {
                return;
            }
        }

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        if (prefab == null)
        {
            throw new System.InvalidOperationException($"Missing prefab at {prefabPath}");
        }

        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        instance.name = expectedName;
    }
}
