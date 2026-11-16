#if UNITY_EDITOR
using System.Reflection;
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.RunSummary;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Shop;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// APR-41: rebuild RunSummary choice-row UI, host under UIRoot Screens, wire shop signal bus.
/// </summary>
public static class Apr41WireRunSummary
{
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string UiServicePath = "Assets/Runtime/UI/Framework/UI Service.asset";
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string RunSummaryPrefabPath = "Assets/Runtime/UI/Screens/RunSummary/RunSummaryScreen.prefab";
    private const string ChoiceRowPrefabPath = "Assets/Runtime/UI/Screens/RunSummary/RunChoiceRow.prefab";
    private const string ShopMenuPrefabPath = "Assets/Runtime/UI/Screens/Shop/ShopMenu.prefab";

    public static string Run()
    {
        var log = new StringBuilder();
        var bus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        var uiService = AssetDatabase.LoadAssetAtPath<UIService>(UiServicePath);
        if (bus == null || uiService == null)
        {
            return "FAIL: missing Signal Bus or UI Service.";
        }

        var rowPrefab = EnsureChoiceRowPrefab(log);
        RebuildRunSummaryPrefab(rowPrefab, bus, uiService, log);
        WireUiRoot(log);
        WireShopSignalBus(bus, log);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return log.ToString();
    }

    private static GameObject EnsureChoiceRowPrefab(StringBuilder log)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ChoiceRowPrefabPath);
        if (existing != null)
        {
            log.AppendLine($"Choice row prefab exists: {ChoiceRowPrefabPath}");
            return existing;
        }

        var root = new GameObject("RunChoiceRow", typeof(RectTransform));
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.sizeDelta = new Vector2(700f, 88f);

        var background = root.AddComponent<Image>();
        background.color = new Color(0.12f, 0.12f, 0.14f, 0.92f);

        var iconGo = CreateUiChild(root.transform, "Icon");
        var iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(12f, 0f);
        iconRt.sizeDelta = new Vector2(56f, 56f);
        var iconImage = iconGo.AddComponent<Image>();
        iconImage.enabled = false;

        var sourceGo = CreateUiChild(root.transform, "Source");
        var sourceRt = sourceGo.GetComponent<RectTransform>();
        sourceRt.anchorMin = new Vector2(1f, 0.55f);
        sourceRt.anchorMax = new Vector2(1f, 0.55f);
        sourceRt.pivot = new Vector2(1f, 0.5f);
        sourceRt.anchoredPosition = new Vector2(-16f, 0f);
        sourceRt.sizeDelta = new Vector2(120f, 28f);
        var sourceText = sourceGo.AddComponent<TextMeshProUGUI>();
        sourceText.fontSize = 18f;
        sourceText.alignment = TextAlignmentOptions.MidlineRight;
        sourceText.text = "Offering";

        var titleGo = CreateUiChild(root.transform, "Title");
        var titleRt = titleGo.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.5f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(84f, 0f);
        titleRt.offsetMax = new Vector2(-140f, -8f);
        var titleText = titleGo.AddComponent<TextMeshProUGUI>();
        titleText.fontSize = 24f;
        titleText.alignment = TextAlignmentOptions.MidlineLeft;
        titleText.text = "Title";

        var descriptionGo = CreateUiChild(root.transform, "Description");
        var descriptionRt = descriptionGo.GetComponent<RectTransform>();
        descriptionRt.anchorMin = new Vector2(0f, 0f);
        descriptionRt.anchorMax = new Vector2(1f, 0.5f);
        descriptionRt.offsetMin = new Vector2(84f, 8f);
        descriptionRt.offsetMax = new Vector2(-140f, 0f);
        var descriptionText = descriptionGo.AddComponent<TextMeshProUGUI>();
        descriptionText.fontSize = 18f;
        descriptionText.alignment = TextAlignmentOptions.TopLeft;
        descriptionText.text = "Description";

        var binder = root.AddComponent<RunChoiceRowBinder>();
        var rowView = new RunChoiceRowView();
        SetField(rowView, "iconImage", iconImage);
        SetField(rowView, "titleText", titleText);
        SetField(rowView, "descriptionText", descriptionText);
        SetField(rowView, "sourceText", sourceText);
        SetField(binder, "row", rowView);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, ChoiceRowPrefabPath);
        Object.DestroyImmediate(root);
        log.AppendLine($"Created choice row prefab: {ChoiceRowPrefabPath}");
        return prefab;
    }

    private static void RebuildRunSummaryPrefab(
        GameObject rowPrefab,
        ScriptableSignalBus bus,
        UIService uiService,
        StringBuilder log)
    {
        var contents = PrefabUtility.LoadPrefabContents(RunSummaryPrefabPath);
        try
        {
            var screen = contents.GetComponent<RunSummaryScreen>();
            var view = contents.GetComponent<RunSummaryView>();
            if (screen == null || view == null)
            {
                log.AppendLine("FAIL: RunSummaryScreen/View missing on prefab.");
                return;
            }

            SetField(screen, "signalBus", bus);
            SetField(screen, "uiService", uiService);
            SetField(screen, "id", "RunSummary");
            SetField(screen, "pausesGameplay", true);

            var panel = contents.transform.Find("Panel");
            if (panel == null)
            {
                log.AppendLine("FAIL: Panel missing under RunSummaryScreen.");
                return;
            }

            // Shrink details to stats-only block.
            var details = panel.Find("Details") as RectTransform;
            if (details != null)
            {
                details.anchoredPosition = new Vector2(0f, 140f);
                details.sizeDelta = new Vector2(700f, 140f);
            }

            var scroll = EnsureScrollRect(panel, log);
            SetField(view, "choiceContent", scroll.content);
            SetField(view, "choiceRowPrefab", rowPrefab);

            PrefabUtility.SaveAsPrefabAsset(contents, RunSummaryPrefabPath);
            log.AppendLine("Rebuilt RunSummaryScreen prefab with choice ScrollRect.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }
    }

    private static ScrollRect EnsureScrollRect(Transform panel, StringBuilder log)
    {
        var existing = panel.Find("ChoiceScroll");
        if (existing != null)
        {
            Object.DestroyImmediate(existing.gameObject);
        }

        var scrollGo = CreateUiChild(panel, "ChoiceScroll");
        var scrollRt = scrollGo.GetComponent<RectTransform>();
        scrollRt.anchorMin = new Vector2(0.5f, 0.5f);
        scrollRt.anchorMax = new Vector2(0.5f, 0.5f);
        scrollRt.anchoredPosition = new Vector2(0f, -40f);
        scrollRt.sizeDelta = new Vector2(740f, 280f);

        var viewportGo = CreateUiChild(scrollGo.transform, "Viewport");
        var viewportRt = viewportGo.GetComponent<RectTransform>();
        Stretch(viewportRt);
        var viewportImage = viewportGo.AddComponent<Image>();
        viewportImage.color = new Color(0f, 0f, 0f, 0.35f);
        var mask = viewportGo.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        var contentGo = CreateUiChild(viewportGo.transform, "Content");
        var contentRt = contentGo.GetComponent<RectTransform>();
        contentRt.anchorMin = new Vector2(0f, 1f);
        contentRt.anchorMax = new Vector2(1f, 1f);
        contentRt.pivot = new Vector2(0.5f, 1f);
        contentRt.anchoredPosition = Vector2.zero;
        contentRt.sizeDelta = new Vector2(0f, 0f);
        var layout = contentGo.AddComponent<VerticalLayoutGroup>();
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.spacing = 8f;
        layout.padding = new RectOffset(8, 8, 8, 8);
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        layout.childForceExpandWidth = true;
        var fitter = contentGo.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scroll = scrollGo.AddComponent<ScrollRect>();
        scroll.viewport = viewportRt;
        scroll.content = contentRt;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        log.AppendLine("Added ChoiceScroll under RunSummary Panel.");
        return scroll;
    }

    private static void WireUiRoot(StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(UiRootPrefabPath);
        try
        {
            var uiRoot = root.GetComponent<UIRoot>();
            var screens = root.transform.Find("Screens");
            if (uiRoot == null || screens == null)
            {
                log.AppendLine("FAIL: UIRoot or Screens layer missing.");
                return;
            }

            var existing = root.GetComponentInChildren<RunSummaryScreen>(true);
            RunSummaryScreen summaryScreen;
            if (existing == null)
            {
                var summaryPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RunSummaryPrefabPath);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(summaryPrefab, screens);
                instance.name = "RunSummaryScreen";
                summaryScreen = instance.GetComponent<RunSummaryScreen>();
            }
            else
            {
                summaryScreen = existing;
                summaryScreen.transform.SetParent(screens, false);
            }

            // Stay active so Awake builds the presenter and subscribes to RunEndedSignal.
            // The view panel stays hidden until a run ends.
            summaryScreen.gameObject.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(root, UiRootPrefabPath);
            log.AppendLine("Hosted RunSummaryScreen under UIRoot/Screens (active for signal subscribe).");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireShopSignalBus(ScriptableSignalBus bus, StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(ShopMenuPrefabPath);
        try
        {
            var shop = root.GetComponent<ShopScreen>() ?? root.GetComponentInChildren<ShopScreen>(true);
            if (shop == null)
            {
                log.AppendLine("WARN: ShopScreen missing on ShopMenu prefab.");
                return;
            }

            SetField(shop, "signalBus", bus);
            PrefabUtility.SaveAsPrefabAsset(root, ShopMenuPrefabPath);
            log.AppendLine("Wired signalBus onto ShopScreen.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        // Also ensure nested UIRoot instance gets the same serialized value if overridden.
        var uiRoot = PrefabUtility.LoadPrefabContents(UiRootPrefabPath);
        try
        {
            var shop = uiRoot.GetComponentInChildren<ShopScreen>(true);
            if (shop != null)
            {
                SetField(shop, "signalBus", bus);
                PrefabUtility.SaveAsPrefabAsset(uiRoot, UiRootPrefabPath);
                log.AppendLine("Wired signalBus onto UIRoot ShopScreen instance.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(uiRoot);
        }
    }

    private static GameObject CreateUiChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    private static void SetField(object target, string fieldName, object value)
    {
        var type = target.GetType();
        FieldInfo field = null;
        while (type != null && field == null)
        {
            field = type.GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
            type = type.BaseType;
        }

        if (field == null)
        {
            throw new System.MissingFieldException(target.GetType().FullName, fieldName);
        }

        field.SetValue(target, value);
    }
}
#endif
