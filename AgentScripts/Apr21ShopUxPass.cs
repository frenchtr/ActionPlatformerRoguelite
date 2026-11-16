#if UNITY_EDITOR
using System.Reflection;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.InteractPrompt;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.OnScreenControls;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Shop;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// APR-21 UX pass: GameplayInputGate asset, InteractPrompt HUD MVP, shop card relayout,
/// pausesGameplay on shop, and wiring gate/signal refs into player + shop counter.
/// </summary>
public static class Apr21ShopUxPass
{
    private const string GatePath = "Assets/Runtime/PlayerCharacter/Gameplay Input Gate.asset";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string InteractPromptPrefabPath = "Assets/Runtime/UI/HUD/InteractPrompt/InteractPrompt.prefab";
    private const string HudPrefabPath = "Assets/Runtime/UI/HUD/HUD.prefab";
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string ShopMenuPrefabPath = "Assets/Runtime/UI/Screens/Shop/ShopMenu.prefab";
    private const string PlayerPrefabPath = "Assets/Runtime/PlayerCharacter/PlayerCharacter.prefab";
    private const string OnScreenControlsPrefabPath = "Assets/Runtime/UI/OnScreenControls/OnScreenControls.prefab";
    private const string ShopScenePath = "Assets/Scenes/Gameplay/Rooms/Shop.unity";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var gate = EnsureGate(log);
        var bus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        if (gate == null || bus == null)
        {
            return "FAIL: missing GameplayInputGate or Signal Bus.";
        }

        EnsureInteractPromptPrefab(gate, bus, log);
        WireInteractPromptIntoHud(gate, bus, log);
        WireUiRootGate(gate, log);
        RelayoutShopMenu(log);
        WirePlayerPrefab(gate, log);
        WireOnScreenControls(gate, log);
        WireShopCounter(gate, bus, log);

        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    private static GameplayInputGate EnsureGate(System.Text.StringBuilder log)
    {
        var gate = AssetDatabase.LoadAssetAtPath<GameplayInputGate>(GatePath);
        if (gate != null)
        {
            log.AppendLine($"Gate exists: {GatePath}");
            return gate;
        }

        gate = ScriptableObject.CreateInstance<GameplayInputGate>();
        AssetDatabase.CreateAsset(gate, GatePath);
        log.AppendLine($"Created gate: {GatePath}");
        return gate;
    }

    private static void EnsureInteractPromptPrefab(
        GameplayInputGate gate,
        ScriptableSignalBus bus,
        System.Text.StringBuilder log)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(InteractPromptPrefabPath);
        if (existing != null)
        {
            var root = PrefabUtility.LoadPrefabContents(InteractPromptPrefabPath);
            try
            {
                WirePromptComponents(root, gate, bus);
                PrefabUtility.SaveAsPrefabAsset(root, InteractPromptPrefabPath);
                log.AppendLine("Updated InteractPrompt prefab wiring.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return;
        }

        System.IO.Directory.CreateDirectory("Assets/Runtime/UI/HUD/InteractPrompt");
        var go = new GameObject("InteractPrompt", typeof(RectTransform), typeof(InteractPrompt), typeof(InteractPromptView));
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.18f);
        rt.anchorMax = new Vector2(0.5f, 0.18f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(420f, 56f);

        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(go.transform, false);
        var panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = Vector2.zero;
        panelRt.anchorMax = Vector2.one;
        panelRt.offsetMin = Vector2.zero;
        panelRt.offsetMax = Vector2.zero;
        var panelImage = panel.GetComponent<Image>();
        panelImage.color = new Color(0f, 0f, 0f, 0.65f);
        panelImage.raycastTarget = false;

        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(panel.transform, false);
        var labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = new Vector2(12f, 8f);
        labelRt.offsetMax = new Vector2(-12f, -8f);
        var label = labelGo.GetComponent<TextMeshProUGUI>();
        label.text = "[E] Interact";
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 28f;
        label.raycastTarget = false;
        label.color = Color.white;

        WirePromptComponents(go, gate, bus);
        PrefabUtility.SaveAsPrefabAsset(go, InteractPromptPrefabPath);
        Object.DestroyImmediate(go);
        log.AppendLine($"Created InteractPrompt prefab: {InteractPromptPrefabPath}");
    }

    private static void WirePromptComponents(GameObject root, GameplayInputGate gate, ScriptableSignalBus bus)
    {
        var view = root.GetComponent<InteractPromptView>();
        var composition = root.GetComponent<InteractPrompt>();
        var panel = root.transform.Find("Panel");
        var label = root.GetComponentInChildren<TextMeshProUGUI>(true);
        SetField(view, "root", panel != null ? panel.gameObject : root);
        SetField(view, "labelText", label);
        SetField(composition, "view", view);
        SetField(composition, "signalBus", bus);
        SetField(composition, "inputGate", gate);
        root.SetActive(true);
        if (panel != null)
        {
            panel.gameObject.SetActive(false);
        }
    }

    private static void WireInteractPromptIntoHud(
        GameplayInputGate gate,
        ScriptableSignalBus bus,
        System.Text.StringBuilder log)
    {
        var promptPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(InteractPromptPrefabPath);
        if (promptPrefab == null)
        {
            log.AppendLine("WARN: InteractPrompt prefab missing; skip HUD wire.");
            return;
        }

        var hud = PrefabUtility.LoadPrefabContents(HudPrefabPath);
        try
        {
            var existing = hud.GetComponentInChildren<InteractPrompt>(true);
            if (existing == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(promptPrefab, hud.transform);
                instance.name = "InteractPrompt";
                existing = instance.GetComponent<InteractPrompt>();
            }

            WirePromptComponents(existing.gameObject, gate, bus);
            PrefabUtility.SaveAsPrefabAsset(hud, HudPrefabPath);
            log.AppendLine("Wired InteractPrompt into HUD.prefab.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(hud);
        }
    }

    private static void WireUiRootGate(GameplayInputGate gate, System.Text.StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(UiRootPrefabPath);
        try
        {
            var uiRoot = root.GetComponent<UIRoot>();
            SetField(uiRoot, "inputGate", gate);
            PrefabUtility.SaveAsPrefabAsset(root, UiRootPrefabPath);
            log.AppendLine("Wired GameplayInputGate onto UIRoot.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void RelayoutShopMenu(System.Text.StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(ShopMenuPrefabPath);
        try
        {
            var screen = root.GetComponent<ShopScreen>();
            SetField(screen, "pausesGameplay", true);

            var panel = FindChild(root.transform, "Panel");
            if (panel != null)
            {
                var panelRt = panel.GetComponent<RectTransform>();
                panelRt.sizeDelta = new Vector2(1100f, 520f);
            }

            var cards = FindChild(root.transform, "Cards");
            if (cards != null)
            {
                var hlg = cards.GetComponent<HorizontalLayoutGroup>();
                if (hlg != null)
                {
                    hlg.spacing = 24f;
                    hlg.padding = new RectOffset(24, 24, 12, 12);
                    hlg.childAlignment = TextAnchor.MiddleCenter;
                    hlg.childControlWidth = true;
                    hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = true;
                    hlg.childForceExpandHeight = true;
                }

                for (var i = 0; i < cards.childCount; i++)
                {
                    RelayoutCard(cards.GetChild(i));
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, ShopMenuPrefabPath);
            log.AppendLine("Relayouted ShopMenu cards + pausesGameplay=true.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void RelayoutCard(Transform card)
    {
        var le = card.GetComponent<LayoutElement>();
        if (le == null)
        {
            le = card.gameObject.AddComponent<LayoutElement>();
        }

        le.preferredWidth = 240f;
        le.preferredHeight = 380f;
        le.flexibleWidth = 1f;
        le.flexibleHeight = 1f;

        var vlg = card.GetComponent<VerticalLayoutGroup>();
        if (vlg == null)
        {
            vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
        }

        vlg.padding = new RectOffset(16, 16, 16, 16);
        vlg.spacing = 10f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        ReorderCardChild(card, "Icon", 0, preferredHeight: 72f, flexibleHeight: 0f, fontSize: 0f);
        ReorderCardChild(card, "Title", 1, preferredHeight: 40f, flexibleHeight: 0f, fontSize: 24f);
        ReorderCardChild(card, "Description", 2, preferredHeight: 140f, flexibleHeight: 1f, fontSize: 18f);
        ReorderCardChild(card, "Price", 3, preferredHeight: 36f, flexibleHeight: 0f, fontSize: 22f);
    }

    private static void ReorderCardChild(
        Transform card,
        string name,
        int siblingIndex,
        float preferredHeight,
        float flexibleHeight,
        float fontSize)
    {
        var child = FindChild(card, name);
        if (child == null)
        {
            return;
        }

        child.SetSiblingIndex(siblingIndex);
        var rt = child.GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, preferredHeight);
            rt.offsetMin = new Vector2(0f, rt.offsetMin.y);
            rt.offsetMax = new Vector2(0f, rt.offsetMax.y);
        }

        var le = child.GetComponent<LayoutElement>();
        if (le == null)
        {
            le = child.gameObject.AddComponent<LayoutElement>();
        }

        le.preferredHeight = preferredHeight;
        le.flexibleHeight = flexibleHeight;
        le.minHeight = Mathf.Min(24f, preferredHeight);

        var tmp = child.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
        {
            if (fontSize > 0f)
            {
                tmp.fontSize = fontSize;
            }

            tmp.textWrappingMode = name == "Description" || name == "Title"
                ? TextWrappingModes.Normal
                : TextWrappingModes.NoWrap;
            tmp.overflowMode = name == "Description"
                ? TextOverflowModes.Ellipsis
                : TextOverflowModes.Overflow;
            tmp.alignment = name == "Description"
                ? TextAlignmentOptions.Top
                : TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
        }

        if (name == "Icon")
        {
            var image = child.GetComponent<Image>();
            if (image != null)
            {
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
        }
    }

    private static void WirePlayerPrefab(GameplayInputGate gate, System.Text.StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
        try
        {
            var input = root.GetComponentInChildren<PlayerCharacterInput>(true);
            if (input != null)
            {
                SetField(input, "inputGate", gate);
            }

            var ability = root.GetComponentInChildren<SignatureAbilityBehaviour>(true);
            if (ability != null)
            {
                SetField(ability, "inputGate", gate);
            }

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            log.AppendLine("Wired GameplayInputGate onto PlayerCharacter input + ability.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireOnScreenControls(GameplayInputGate gate, System.Text.StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(OnScreenControlsPrefabPath);
        try
        {
            var visualizer = root.GetComponentInChildren<OnScreenControlsVisualizer>(true);
            if (visualizer == null)
            {
                log.AppendLine("WARN: OnScreenControlsVisualizer missing.");
                return;
            }

            var canvasGroup = root.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = root.AddComponent<CanvasGroup>();
            }

            SetField(visualizer, "inputGate", gate);
            SetField(visualizer, "canvasGroup", canvasGroup);
            PrefabUtility.SaveAsPrefabAsset(root, OnScreenControlsPrefabPath);
            log.AppendLine("Wired GameplayInputGate onto OnScreenControls.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireShopCounter(
        GameplayInputGate gate,
        ScriptableSignalBus bus,
        System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(ShopScenePath, OpenSceneMode.Single);
        var counter = Object.FindAnyObjectByType<ShopCounterInteractable>();
        if (counter == null)
        {
            log.AppendLine("WARN: ShopCounterInteractable missing in Shop.unity.");
            return;
        }

        SetField(counter, "signalBus", bus);
        SetField(counter, "inputGate", gate);
        // Drop legacy world-space prompt child if present.
        var legacy = counter.transform.Find("Prompt");
        if (legacy != null)
        {
            Object.DestroyImmediate(legacy.gameObject);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Wired ShopCounter to signal bus + gate; removed world Prompt.");
    }

    private static Transform FindChild(Transform parent, string name)
    {
        for (var i = 0; i < parent.childCount; i++)
        {
            var child = parent.GetChild(i);
            if (child.name == name)
            {
                return child;
            }

            var nested = FindChild(child, name);
            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    private static void SetField(object target, string fieldName, object value)
    {
        var type = target.GetType();
        while (type != null)
        {
            var field = type.GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(target, value);
                return;
            }

            type = type.BaseType;
        }

        throw new System.MissingFieldException(target.GetType().Name, fieldName);
    }
}
#endif
