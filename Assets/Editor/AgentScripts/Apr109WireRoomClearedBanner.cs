#if UNITY_EDITOR
using System.Text;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.RoomClearedBanner;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// APR-109: create RoomClearedBanner prefab and host it under HUD.prefab.
/// </summary>
public static class Apr109WireRoomClearedBanner
{
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string BannerPrefabPath = "Assets/Runtime/UI/HUD/RoomClearedBanner/RoomClearedBanner.prefab";
    private const string HudPrefabPath = "Assets/Runtime/UI/HUD/HUD.prefab";

    [MenuItem("APR/Agent/APR-109 Wire Room Cleared Banner")]
    public static void MenuRun()
    {
        Debug.Log(Run());
    }

    public static string Run()
    {
        var log = new StringBuilder();
        var bus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        if (bus == null)
        {
            return "FAIL: missing Scriptable Signal Bus.";
        }

        EnsureBannerPrefab(bus, log);
        WireIntoHud(log);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        return log.ToString();
    }

    private static void EnsureBannerPrefab(ScriptableSignalBus bus, StringBuilder log)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(BannerPrefabPath);
        if (existing != null)
        {
            log.AppendLine($"Banner prefab exists: {BannerPrefabPath}");
            EnsureBannerWiring(existing, bus, log);
            return;
        }

        var root = new GameObject("RoomClearedBanner", typeof(RectTransform));
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.5f, 0.72f);
        rootRt.anchorMax = new Vector2(0.5f, 0.72f);
        rootRt.pivot = new Vector2(0.5f, 0.5f);
        rootRt.sizeDelta = new Vector2(520f, 120f);
        rootRt.anchoredPosition = Vector2.zero;

        var canvasGroup = root.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        var labelGo = CreateUiChild(root.transform, "Label");
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = new Vector2(0f, 0.35f);
        labelRt.anchorMax = new Vector2(1f, 1f);
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;
        var label = labelGo.AddComponent<TextMeshProUGUI>();
        label.text = "Cleared";
        label.fontSize = 56f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color(0.86f, 0.74f, 0.45f, 1f);
        label.raycastTarget = false;

        var accentGo = CreateUiChild(root.transform, "AccentLine");
        var accentRt = accentGo.GetComponent<RectTransform>();
        accentRt.anchorMin = new Vector2(0.5f, 0.28f);
        accentRt.anchorMax = new Vector2(0.5f, 0.28f);
        accentRt.pivot = new Vector2(0.5f, 0.5f);
        accentRt.sizeDelta = new Vector2(72f, 2f);
        accentRt.anchoredPosition = Vector2.zero;
        var accent = accentGo.AddComponent<Image>();
        accent.color = new Color(0.93f, 0.91f, 0.86f, 0.55f);
        accent.raycastTarget = false;

        var view = root.AddComponent<RoomClearedBannerView>();
        var composition = root.AddComponent<RoomClearedBanner>();

        var viewSo = new SerializedObject(view);
        viewSo.FindProperty("canvasGroup").objectReferenceValue = canvasGroup;
        viewSo.FindProperty("labelText").objectReferenceValue = label;
        viewSo.FindProperty("accentLine").objectReferenceValue = accent;
        viewSo.ApplyModifiedPropertiesWithoutUndo();

        var rootSo = new SerializedObject(composition);
        rootSo.FindProperty("view").objectReferenceValue = view;
        rootSo.FindProperty("signalBus").objectReferenceValue = bus;
        rootSo.ApplyModifiedPropertiesWithoutUndo();

        PrefabUtility.SaveAsPrefabAsset(root, BannerPrefabPath);
        Object.DestroyImmediate(root);
        log.AppendLine($"Created banner prefab: {BannerPrefabPath}");
    }

    private static void EnsureBannerWiring(GameObject prefab, ScriptableSignalBus bus, StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(BannerPrefabPath);
        try
        {
            var view = root.GetComponent<RoomClearedBannerView>();
            var composition = root.GetComponent<RoomClearedBanner>();
            if (view == null || composition == null)
            {
                log.AppendLine("WARN: banner prefab missing view/composition components.");
                return;
            }

            var viewSo = new SerializedObject(view);
            if (viewSo.FindProperty("canvasGroup").objectReferenceValue == null)
            {
                viewSo.FindProperty("canvasGroup").objectReferenceValue = root.GetComponent<CanvasGroup>();
            }

            if (viewSo.FindProperty("labelText").objectReferenceValue == null)
            {
                viewSo.FindProperty("labelText").objectReferenceValue =
                    root.transform.Find("Label")?.GetComponent<TMP_Text>();
            }

            if (viewSo.FindProperty("accentLine").objectReferenceValue == null)
            {
                viewSo.FindProperty("accentLine").objectReferenceValue =
                    root.transform.Find("AccentLine")?.GetComponent<Graphic>();
            }

            viewSo.ApplyModifiedPropertiesWithoutUndo();

            var rootSo = new SerializedObject(composition);
            rootSo.FindProperty("view").objectReferenceValue = view;
            rootSo.FindProperty("signalBus").objectReferenceValue = bus;
            rootSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, BannerPrefabPath);
            log.AppendLine("Refreshed banner prefab wiring.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireIntoHud(StringBuilder log)
    {
        var bannerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BannerPrefabPath);
        if (bannerPrefab == null)
        {
            log.AppendLine("FAIL: banner prefab missing after create.");
            return;
        }

        var hud = PrefabUtility.LoadPrefabContents(HudPrefabPath);
        try
        {
            var existing = hud.transform.Find("RoomClearedBanner");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
                log.AppendLine("Removed previous RoomClearedBanner instance from HUD.");
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(bannerPrefab, hud.transform);
            instance.name = "RoomClearedBanner";
            PrefabUtility.SaveAsPrefabAsset(hud, HudPrefabPath);
            log.AppendLine("Hosted RoomClearedBanner under HUD.prefab.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hud);
        }
    }

    private static GameObject CreateUiChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }
}
#endif
