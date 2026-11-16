#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Shop;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// APR-21 editor wiring: shop menu prefab, UIRoot shop screen, gold grant on Gameplay,
/// and ShopCounter in the kitbash Shop room (APR-20 chain).
/// </summary>
public static class Apr21WireShop
{
    private const string GoldWalletPath = "Assets/Runtime/Gold/Gold Wallet.asset";
    private const string StockPoolPath = "Assets/Runtime/Shop/Shop Stock Pool.asset";
    private const string SignalBusPath = "Assets/Runtime/Core/Signals/Scriptable Signal Bus.asset";
    private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string ShopMenuPrefabPath = "Assets/Runtime/UI/Screens/Shop/ShopMenu.prefab";
    private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
    private const string ShopScenePath = "Assets/Scenes/Gameplay/Rooms/Shop.unity";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var wallet = AssetDatabase.LoadAssetAtPath<GoldWallet>(GoldWalletPath);
        var stockPool = AssetDatabase.LoadAssetAtPath<ShopStockPool>(StockPoolPath);
        var signalBus = AssetDatabase.LoadAssetAtPath<ScriptableSignalBus>(SignalBusPath);
        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);

        if (wallet == null || stockPool == null || signalBus == null)
        {
            return "FAIL: missing Gold Wallet, Shop Stock Pool, or Signal Bus asset.";
        }

        var shopMenu = EnsureShopMenuPrefab(log);
        WireUiRoot(shopMenu, wallet, stockPool, log);
        WireGameplayGoldGrant(wallet, signalBus, log);
        WireShopRoomCounter(actions, log);

        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    private static GameObject EnsureShopMenuPrefab(System.Text.StringBuilder log)
    {
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ShopMenuPrefabPath);
        if (existing != null)
        {
            log.AppendLine($"ShopMenu prefab exists: {ShopMenuPrefabPath}");
            return existing;
        }

        Directory.CreateDirectory("Assets/Runtime/UI/Screens/Shop");

        var root = new GameObject("ShopMenu", typeof(RectTransform), typeof(ShopScreen), typeof(ShopMenuView));
        var rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        var dimmer = CreateUiChild(root.transform, "Dimmer");
        var dimmerImage = dimmer.AddComponent<Image>();
        dimmerImage.color = new Color(0f, 0f, 0f, 0.65f);
        StretchFull(dimmer.GetComponent<RectTransform>());

        var panel = CreateUiChild(root.transform, "Panel");
        var panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(900f, 420f);
        panel.AddComponent<Image>().color = new Color(0.12f, 0.12f, 0.14f, 0.95f);

        var gold = CreateUiChild(panel.transform, "GoldLabel");
        var goldRt = gold.GetComponent<RectTransform>();
        goldRt.anchorMin = new Vector2(0f, 1f);
        goldRt.anchorMax = new Vector2(1f, 1f);
        goldRt.pivot = new Vector2(0.5f, 1f);
        goldRt.anchoredPosition = new Vector2(0f, -12f);
        goldRt.sizeDelta = new Vector2(-24f, 36f);
        var goldText = gold.AddComponent<TextMeshProUGUI>();
        goldText.text = "Gold: 0";
        goldText.alignment = TextAlignmentOptions.Center;
        goldText.fontSize = 28f;

        var cardsRow = CreateUiChild(panel.transform, "Cards");
        var cardsRt = cardsRow.GetComponent<RectTransform>();
        cardsRt.anchorMin = new Vector2(0f, 0.2f);
        cardsRt.anchorMax = new Vector2(1f, 0.85f);
        cardsRt.offsetMin = new Vector2(16f, 0f);
        cardsRt.offsetMax = new Vector2(-16f, 0f);
        var layout = cardsRow.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childForceExpandHeight = true;
        layout.childForceExpandWidth = true;

        var cards = new ShopCardView[4];
        for (var i = 0; i < 4; i++)
        {
            cards[i] = CreateCard(cardsRow.transform, i);
        }

        var leave = CreateUiChild(panel.transform, "LeaveButton");
        var leaveRt = leave.GetComponent<RectTransform>();
        leaveRt.anchorMin = new Vector2(0.5f, 0f);
        leaveRt.anchorMax = new Vector2(0.5f, 0f);
        leaveRt.pivot = new Vector2(0.5f, 0f);
        leaveRt.anchoredPosition = new Vector2(0f, 16f);
        leaveRt.sizeDelta = new Vector2(180f, 44f);
        leave.AddComponent<Image>().color = new Color(0.25f, 0.25f, 0.3f, 1f);
        var leaveButton = leave.AddComponent<Button>();
        var leaveLabel = CreateUiChild(leave.transform, "Label");
        StretchFull(leaveLabel.GetComponent<RectTransform>());
        var leaveText = leaveLabel.AddComponent<TextMeshProUGUI>();
        leaveText.text = "Leave";
        leaveText.alignment = TextAlignmentOptions.Center;
        leaveText.fontSize = 24f;

        var view = root.GetComponent<ShopMenuView>();
        SetField(view, "root", root);
        SetField(view, "cards", cards);
        SetField(view, "goldLabel", goldText);
        SetField(view, "leaveButton", leaveButton);

        var screen = root.GetComponent<ShopScreen>();
        SetField(screen, "view", view);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, ShopMenuPrefabPath);
        Object.DestroyImmediate(root);
        log.AppendLine($"Created ShopMenu prefab: {ShopMenuPrefabPath}");
        return prefab;
    }

    private static ShopCardView CreateCard(Transform parent, int index)
    {
        var card = CreateUiChild(parent, $"Card_{index}");
        card.AddComponent<Image>().color = new Color(0.18f, 0.18f, 0.22f, 1f);
        var button = card.AddComponent<Button>();

        var title = CreateUiChild(card.transform, "Title");
        var titleRt = title.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.7f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.offsetMin = new Vector2(8f, 0f);
        titleRt.offsetMax = new Vector2(-8f, -8f);
        var titleText = title.AddComponent<TextMeshProUGUI>();
        titleText.fontSize = 20f;
        titleText.alignment = TextAlignmentOptions.Center;

        var description = CreateUiChild(card.transform, "Description");
        var descriptionRt = description.GetComponent<RectTransform>();
        descriptionRt.anchorMin = new Vector2(0f, 0.25f);
        descriptionRt.anchorMax = new Vector2(1f, 0.7f);
        descriptionRt.offsetMin = new Vector2(8f, 0f);
        descriptionRt.offsetMax = new Vector2(-8f, 0f);
        var descriptionText = description.AddComponent<TextMeshProUGUI>();
        descriptionText.fontSize = 16f;
        descriptionText.alignment = TextAlignmentOptions.Top;

        var price = CreateUiChild(card.transform, "Price");
        var priceRt = price.GetComponent<RectTransform>();
        priceRt.anchorMin = new Vector2(0f, 0f);
        priceRt.anchorMax = new Vector2(1f, 0.25f);
        priceRt.offsetMin = new Vector2(8f, 8f);
        priceRt.offsetMax = new Vector2(-8f, 0f);
        var priceText = price.AddComponent<TextMeshProUGUI>();
        priceText.fontSize = 18f;
        priceText.alignment = TextAlignmentOptions.Center;

        var icon = CreateUiChild(card.transform, "Icon");
        var iconRt = icon.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.5f, 0.55f);
        iconRt.anchorMax = new Vector2(0.5f, 0.55f);
        iconRt.sizeDelta = new Vector2(48f, 48f);
        var iconImage = icon.AddComponent<Image>();
        iconImage.enabled = false;

        var cardView = new ShopCardView();
        SetField(cardView, "button", button);
        SetField(cardView, "iconImage", iconImage);
        SetField(cardView, "titleText", titleText);
        SetField(cardView, "descriptionText", descriptionText);
        SetField(cardView, "priceText", priceText);
        return cardView;
    }

    private static void WireUiRoot(
        GameObject shopMenuPrefab,
        GoldWallet wallet,
        ShopStockPool stockPool,
        System.Text.StringBuilder log)
    {
        var uiRootPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(UiRootPrefabPath);
        if (uiRootPrefab == null)
        {
            log.AppendLine("WARN: UIRoot prefab missing.");
            return;
        }

        var root = PrefabUtility.LoadPrefabContents(UiRootPrefabPath);
        try
        {
            var uiRoot = root.GetComponent<UIRoot>();
            var existing = root.GetComponentInChildren<ShopScreen>(true);
            ShopScreen shopScreen;
            if (existing == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(shopMenuPrefab, root.transform);
                instance.name = "ShopMenu";
                shopScreen = instance.GetComponent<ShopScreen>();
            }
            else
            {
                shopScreen = existing;
            }

            SetField(shopScreen, "wallet", wallet);
            SetField(shopScreen, "stockPool", stockPool);
            SetField(shopScreen, "uiRoot", uiRoot);
            var host = Object.FindFirstObjectByType<OfferingHostBehaviour>();
            if (host != null)
            {
                SetField(shopScreen, "recipientHost", host);
            }

            SetField(uiRoot, "shopScreen", shopScreen);
            shopScreen.gameObject.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root, UiRootPrefabPath);
            log.AppendLine("Wired ShopScreen onto UIRoot prefab.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireGameplayGoldGrant(
        GoldWallet wallet,
        ScriptableSignalBus signalBus,
        System.Text.StringBuilder log)
    {
        if (!File.Exists(GameplayScenePath))
        {
            log.AppendLine("WARN: Gameplay.unity missing.");
            return;
        }

        var scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
        var grant = Object.FindFirstObjectByType<RoomClearGoldGrantBehaviour>();
        if (grant == null)
        {
            var go = new GameObject("RoomClearGoldGrant");
            grant = go.AddComponent<RoomClearGoldGrantBehaviour>();
        }

        SetField(grant, "signalBus", signalBus);
        SetField(grant, "wallet", wallet);
        SetField(grant, "amountPerClear", 25);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Wired RoomClearGoldGrantBehaviour in Gameplay.unity (+25 gold / clear).");
    }

    private static void WireShopRoomCounter(
        InputActionAsset actions,
        System.Text.StringBuilder log)
    {
        if (!File.Exists(ShopScenePath))
        {
            log.AppendLine("FAIL: Shop.unity missing (expected Assets/Scenes/Gameplay/Rooms/Shop.unity).");
            return;
        }

        var scene = EditorSceneManager.OpenScene(ShopScenePath, OpenSceneMode.Single);
        var existing = Object.FindFirstObjectByType<ShopCounterInteractable>();
        if (existing == null)
        {
            var counter = GameObject.CreatePrimitive(PrimitiveType.Cube);
            counter.name = "ShopCounter";
            // Room_60x20x22 origin is floor center; sit the counter mid-room on the play plane.
            counter.transform.position = new Vector3(0f, 0.5f, 0f);
            counter.transform.localScale = new Vector3(2f, 1f, 1f);
            Object.DestroyImmediate(counter.GetComponent<Collider>());
            var box = counter.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(1.2f, 1.2f, 1.2f);
            var interactable = counter.AddComponent<ShopCounterInteractable>();
            SetField(interactable, "actions", actions);

            var prompt = new GameObject("Prompt");
            prompt.transform.SetParent(counter.transform, false);
            prompt.transform.localPosition = new Vector3(0f, 1.2f, 0f);
            var promptText = prompt.AddComponent<TextMeshPro>();
            promptText.text = "[E] Shop";
            promptText.fontSize = 3f;
            promptText.alignment = TextAlignmentOptions.Center;
            prompt.SetActive(false);
            SetField(interactable, "promptRoot", prompt);
        }
        else if (actions != null)
        {
            SetField(existing, "actions", actions);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Wired ShopCounterInteractable in Shop.unity.");
    }

    private static GameObject CreateUiChild(Transform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetField(object target, string fieldName, object value)
    {
        var field = target.GetType().GetField(
            fieldName,
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        if (field == null)
        {
            throw new System.MissingFieldException(target.GetType().Name, fieldName);
        }

        field.SetValue(target, value);
    }
}
#endif
