#if UNITY_EDITOR
using System.Reflection;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Shop;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Shop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Creates the run-scoped Shop Stock Ledger and wires it into RunSession + ShopScreen + ShopCounter.
/// </summary>
public static class Apr21WireShopStockLedger
{
    private const string LedgerPath = "Assets/Runtime/Shop/Shop Stock Ledger.asset";
    private const string RunSessionPath = "Assets/Runtime/Run/Run Session.asset";
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string ShopMenuPrefabPath = "Assets/Runtime/UI/Screens/Shop/ShopMenu.prefab";
    private const string ShopScenePath = "Assets/Scenes/Gameplay/Rooms/Shop.unity";

    public static string Run()
    {
        var log = new System.Text.StringBuilder();
        var ledger = EnsureLedger(log);
        WireRunSession(ledger, log);
        WireShopMenuPrefab(ledger, log);
        WireUiRootShopOverride(ledger, log);
        WireShopCounter(log);
        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    private static ShopStockLedger EnsureLedger(System.Text.StringBuilder log)
    {
        var ledger = AssetDatabase.LoadAssetAtPath<ShopStockLedger>(LedgerPath);
        if (ledger != null)
        {
            log.AppendLine($"Ledger exists: {LedgerPath}");
            return ledger;
        }

        ledger = ScriptableObject.CreateInstance<ShopStockLedger>();
        AssetDatabase.CreateAsset(ledger, LedgerPath);
        log.AppendLine($"Created ledger: {LedgerPath}");
        return ledger;
    }

    private static void WireRunSession(ShopStockLedger ledger, System.Text.StringBuilder log)
    {
        var session = AssetDatabase.LoadAssetAtPath<RunSession>(RunSessionPath);
        if (session == null)
        {
            log.AppendLine("WARN: Run Session asset missing.");
            return;
        }

        SetField(session, "shopStockLedger", ledger);
        EditorUtility.SetDirty(session);
        log.AppendLine("Wired ShopStockLedger onto Run Session.");
    }

    private static void WireShopMenuPrefab(ShopStockLedger ledger, System.Text.StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(ShopMenuPrefabPath);
        try
        {
            var screen = root.GetComponent<ShopScreen>();
            SetField(screen, "stockLedger", ledger);
            PrefabUtility.SaveAsPrefabAsset(root, ShopMenuPrefabPath);
            log.AppendLine("Wired stockLedger onto ShopMenu.prefab.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireUiRootShopOverride(ShopStockLedger ledger, System.Text.StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(UiRootPrefabPath);
        try
        {
            var screen = root.GetComponentInChildren<ShopScreen>(true);
            if (screen == null)
            {
                log.AppendLine("WARN: ShopScreen missing under UIRoot.");
                return;
            }

            SetField(screen, "stockLedger", ledger);
            PrefabUtility.SaveAsPrefabAsset(root, UiRootPrefabPath);
            log.AppendLine("Wired stockLedger onto UIRoot ShopScreen instance.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireShopCounter(System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(ShopScenePath, OpenSceneMode.Single);
        var counter = Object.FindAnyObjectByType<ShopCounterInteractable>();
        if (counter == null)
        {
            log.AppendLine("WARN: ShopCounterInteractable missing.");
            return;
        }

        // Empty shopId → resolve from parent Room.RoomId ("Shop").
        SetField(counter, "shopId", string.Empty);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("ShopCounter shopId left empty to inherit Room.RoomId.");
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
