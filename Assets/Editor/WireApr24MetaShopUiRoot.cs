using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Hub.MetaShop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.HubMetaShopEntry;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Moves MetaShop into UIRoot Screens + Hub-only HUD entry button; removes HubMetaUI chrome.
/// </summary>
public static class WireApr24MetaShopUiRoot
{
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string HudPrefabPath = "Assets/Runtime/UI/HUD/HUD.prefab";
    private const string MetaShopPrefabPath = "Assets/Runtime/UI/Hub/MetaShop/MetaShop.prefab";
    private const string HubEntryPrefabPath = "Assets/Runtime/UI/HUD/HubMetaShopEntry/HubMetaShopEntry.prefab";
    private const string HubScenePath = "Assets/Scenes/Hub.unity";
    private const string MetaServicePath = "Assets/Runtime/MetaProgression/Meta Progression Service.asset";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string WalletPath = "Assets/Runtime/Run/Meta Currency Wallet.asset";

    public static string Run()
    {
        var entry = EnsureHubEntryPrefab();
        var shop = ConvertMetaShopPrefabToScreen();
        WireUiRoot(shop, entry);
        WireHud(entry);
        RemoveHubMetaUi();
        AssetDatabase.SaveAssets();
        return $"MetaShop screen + HubMetaShopEntry wired into UIRoot/HUD; HubMetaUI removed ({shop}, {entry})";
    }

    private static string EnsureHubEntryPrefab()
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(HubEntryPrefabPath);
        if (existing != null)
        {
            return HubEntryPrefabPath;
        }

        EnsureFolder("Assets/Runtime/UI/HUD/HubMetaShopEntry");

        var root = new GameObject("HubMetaShopEntry", typeof(RectTransform));
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(1f, 1f);
        rootRt.anchorMax = new Vector2(1f, 1f);
        rootRt.pivot = new Vector2(1f, 1f);
        rootRt.anchoredPosition = new Vector2(-24f, -24f);
        rootRt.sizeDelta = new Vector2(280f, 96f);

        var currencyGo = CreateTmp("Currency", root.transform, new Vector2(0f, 1f), new Vector2(1f, 1f),
            new Vector2(0f, -8f), new Vector2(0f, 36f), 22, TextAlignmentOptions.Right);
        var buttonGo = new GameObject("OpenShopButton", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonGo.transform.SetParent(root.transform, false);
        var buttonRt = buttonGo.GetComponent<RectTransform>();
        buttonRt.anchorMin = new Vector2(0f, 0f);
        buttonRt.anchorMax = new Vector2(1f, 1f);
        buttonRt.offsetMin = new Vector2(0f, 0f);
        buttonRt.offsetMax = new Vector2(0f, -40f);
        buttonGo.GetComponent<Image>().color = new Color(0.15f, 0.15f, 0.18f, 0.92f);
        var buttonLabel = CreateTmp("Label", buttonGo.transform, Vector2.zero, Vector2.one,
            Vector2.zero, Vector2.zero, 24, TextAlignmentOptions.Center);
        buttonLabel.GetComponent<TextMeshProUGUI>().text = "Permanent Upgrades";

        var view = root.AddComponent<HubMetaShopEntryView>();
        var entry = root.AddComponent<HubMetaShopEntry>();

        var viewSo = new SerializedObject(view);
        viewSo.FindProperty("root").objectReferenceValue = root;
        viewSo.FindProperty("openShopButton").objectReferenceValue = buttonGo.GetComponent<Button>();
        viewSo.FindProperty("currencyLabel").objectReferenceValue = currencyGo.GetComponent<TextMeshProUGUI>();
        viewSo.ApplyModifiedPropertiesWithoutUndo();

        var signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        if (signalBus == null)
        {
            signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(
                "Assets/Runtime/Core/Signals/Signal Bus.asset");
        }

        var wallet = AssetDatabase.LoadAssetAtPath<MetaCurrencyWallet>(WalletPath);
        if (wallet == null)
        {
            var guids = AssetDatabase.FindAssets("t:MetaCurrencyWallet");
            if (guids.Length > 0)
            {
                wallet = AssetDatabase.LoadAssetAtPath<MetaCurrencyWallet>(
                    AssetDatabase.GUIDToAssetPath(guids[0]));
            }
        }

        var entrySo = new SerializedObject(entry);
        entrySo.FindProperty("view").objectReferenceValue = view;
        entrySo.FindProperty("signalBus").objectReferenceValue = signalBus;
        entrySo.FindProperty("wallet").objectReferenceValue = wallet;
        entrySo.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, HubEntryPrefabPath);
        Object.DestroyImmediate(root);
        return HubEntryPrefabPath;
    }

    private static string ConvertMetaShopPrefabToScreen()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MetaShopPrefabPath);
        if (prefab == null)
        {
            throw new System.InvalidOperationException($"Missing {MetaShopPrefabPath}");
        }

        var root = PrefabUtility.LoadPrefabContents(MetaShopPrefabPath);
        try
        {
            var rt = root.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
            }

            // Full-screen dimmer behind panel content.
            var dimmer = root.transform.Find("Dimmer");
            if (dimmer == null)
            {
                var dimmerGo = new GameObject("Dimmer", typeof(RectTransform), typeof(Image));
                dimmerGo.transform.SetParent(root.transform, false);
                dimmerGo.transform.SetAsFirstSibling();
                var dimRt = dimmerGo.GetComponent<RectTransform>();
                dimRt.anchorMin = Vector2.zero;
                dimRt.anchorMax = Vector2.one;
                dimRt.offsetMin = Vector2.zero;
                dimRt.offsetMax = Vector2.zero;
                var img = dimmerGo.GetComponent<Image>();
                img.color = new Color(0f, 0f, 0f, 0.65f);
                img.raycastTarget = true;
            }

            // Content panel stays left/center; ensure close button exists.
            EnsureCloseButton(root);

            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(root);

            var screen = root.GetComponent<MetaShopScreen>();
            if (screen == null)
            {
                screen = root.AddComponent<MetaShopScreen>();
            }

            var view = root.GetComponent<MetaShopView>();
            var metaService = AssetDatabase.LoadAssetAtPath<MetaProgressionService>(MetaServicePath);
            var wallet = AssetDatabase.LoadAssetAtPath<MetaCurrencyWallet>(WalletPath);
            if (wallet == null)
            {
                var guids = AssetDatabase.FindAssets("t:MetaCurrencyWallet");
                if (guids.Length > 0)
                {
                    wallet = AssetDatabase.LoadAssetAtPath<MetaCurrencyWallet>(
                        AssetDatabase.GUIDToAssetPath(guids[0]));
                }
            }

            var screenSo = new SerializedObject(screen);
            screenSo.FindProperty("id").stringValue = "MetaShop";
            screenSo.FindProperty("pausesGameplay").boolValue = true;
            screenSo.FindProperty("view").objectReferenceValue = view;
            screenSo.FindProperty("metaProgression").objectReferenceValue = metaService;
            screenSo.FindProperty("wallet").objectReferenceValue = wallet;
            screenSo.ApplyModifiedPropertiesWithoutUndo();

            if (view != null)
            {
                var viewSo = new SerializedObject(view);
                if (viewSo.FindProperty("root") != null)
                {
                    viewSo.FindProperty("root").objectReferenceValue = root;
                }

                var close = root.transform.Find("CloseButton")?.GetComponent<Button>()
                    ?? root.GetComponentInChildren<Button>(true);
                // Prefer explicit CloseButton if present.
                var closeNamed = root.transform.Find("CloseButton");
                if (closeNamed != null)
                {
                    close = closeNamed.GetComponent<Button>();
                }

                if (viewSo.FindProperty("closeButton") != null)
                {
                    viewSo.FindProperty("closeButton").objectReferenceValue = close;
                }

                viewSo.ApplyModifiedPropertiesWithoutUndo();
            }

            PrefabUtility.SaveAsPrefabAsset(root, MetaShopPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return MetaShopPrefabPath;
    }

    private static void EnsureCloseButton(GameObject root)
    {
        if (root.transform.Find("CloseButton") != null)
        {
            return;
        }

        var closeGo = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
        closeGo.transform.SetParent(root.transform, false);
        var rt = closeGo.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-24f, -24f);
        rt.sizeDelta = new Vector2(120f, 48f);
        closeGo.GetComponent<Image>().color = new Color(0.25f, 0.25f, 0.28f, 0.95f);
        var label = CreateTmp("Label", closeGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
            22, TextAlignmentOptions.Center);
        label.GetComponent<TextMeshProUGUI>().text = "Close";
    }

    private static void WireUiRoot(string metaShopPrefabPath, string entryPrefabPath)
    {
        var uiRootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiRootPrefabPath);
        var root = PrefabUtility.LoadPrefabContents(UiRootPrefabPath);
        try
        {
            var uiRoot = root.GetComponent<UIRoot>();
            var screens = FindLayer(root, "Screens");
            var existingScreen = root.GetComponentInChildren<MetaShopScreen>(true);
            if (existingScreen == null)
            {
                var shopPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(metaShopPrefabPath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(shopPrefab, screens);
                instance.name = "MetaShop";
                instance.SetActive(false);
                existingScreen = instance.GetComponent<MetaShopScreen>();
            }

            var uiService = AssetDatabase.LoadAssetAtPath<UIService>(
                "Assets/Runtime/UI/Framework/UI Service.asset");

            var so = new SerializedObject(uiRoot);
            so.FindProperty("metaShopScreen").objectReferenceValue = existingScreen;
            if (uiService != null)
            {
                so.FindProperty("uiService").objectReferenceValue = uiService;
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            var screenSo = new SerializedObject(existingScreen);
            if (uiService != null)
            {
                screenSo.FindProperty("uiService").objectReferenceValue = uiService;
            }

            screenSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, UiRootPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireHud(string entryPrefabPath)
    {
        var hudRoot = PrefabUtility.LoadPrefabContents(HudPrefabPath);
        try
        {
            if (hudRoot.GetComponentInChildren<HubMetaShopEntry>(true) == null)
            {
                var entryPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(entryPrefabPath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(entryPrefab, hudRoot.transform);
                instance.name = "HubMetaShopEntry";
            }

            var entry = hudRoot.GetComponentInChildren<HubMetaShopEntry>(true);
            var uiRoot = AssetDatabase.LoadAssetAtPath<GameObject>(UiRootPrefabPath)
                ?.GetComponent<UIRoot>();
            // Runtime resolve handles UIRoot/MetaShop refs; keep signal/wallet from prefab asset.
            PrefabUtility.SaveAsPrefabAsset(hudRoot, HudPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hudRoot);
        }
    }

    private static void RemoveHubMetaUi()
    {
        var scene = EditorSceneManager.OpenScene(HubScenePath, OpenSceneMode.Single);
        var removed = 0;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.name == "HubMetaUI"
                                || root.GetComponentInChildren<HubCurrencyHud>(true) != null
                || root.GetComponentInChildren<MetaShopScreen>(true) != null)
            {
                // Only strip the dedicated Hub chrome canvas, not level geometry.
                if (root.name == "HubMetaUI" || root.GetComponent<Canvas>() != null)
                {
                    Object.DestroyImmediate(root);
                    removed++;
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"[WireApr24MetaShopUiRoot] Removed {removed} Hub meta UI root(s).");
    }

    private static Transform FindLayer(GameObject uiRoot, string name)
    {
        foreach (Transform child in uiRoot.transform)
        {
            if (child.name == name)
            {
                return child;
            }
        }

        throw new System.InvalidOperationException($"UIRoot missing layer '{name}'");
    }

    private static GameObject CreateTmp(
        string name,
        Transform parent,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 anchoredPos,
        Vector2 sizeDelta,
        float fontSize,
        TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        if (anchorMin == Vector2.zero && anchorMax == Vector2.one && sizeDelta == Vector2.zero)
        {
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        var tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = name;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.raycastTarget = false;
        return go;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        var parts = path.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = current + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
            {
                AssetDatabase.CreateFolder(current, parts[i]);
            }

            current = next;
        }
    }
}
