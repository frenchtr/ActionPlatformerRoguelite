using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

/// <summary>
/// APR-77: Point UIRoot InputSystemUIInputModule at project InputSystem_Actions.
/// </summary>
public static class Apr77WireUiInputModule
{
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string ActionsPath = "Assets/InputSystem_Actions.inputactions";

    public static string Run()
    {
        var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(ActionsPath);
        if (actions == null)
        {
            return $"Missing InputActionAsset at {ActionsPath}";
        }

        var root = PrefabUtility.LoadPrefabContents(UiRootPrefabPath);
        try
        {
            var module = root.GetComponentInChildren<InputSystemUIInputModule>(true);
            if (module == null)
            {
                return "UIRoot has no InputSystemUIInputModule.";
            }

            module.actionsAsset = actions;
            module.move = InputActionReference.Create(actions.FindAction("UI/Navigate", throwIfNotFound: true));
            module.submit = InputActionReference.Create(actions.FindAction("UI/Submit", throwIfNotFound: true));
            module.cancel = InputActionReference.Create(actions.FindAction("UI/Cancel", throwIfNotFound: true));
            module.point = InputActionReference.Create(actions.FindAction("UI/Point", throwIfNotFound: true));
            module.leftClick = InputActionReference.Create(actions.FindAction("UI/Click", throwIfNotFound: true));
            module.middleClick = InputActionReference.Create(actions.FindAction("UI/MiddleClick", throwIfNotFound: true));
            module.rightClick = InputActionReference.Create(actions.FindAction("UI/RightClick", throwIfNotFound: true));
            module.scrollWheel = InputActionReference.Create(actions.FindAction("UI/ScrollWheel", throwIfNotFound: true));
            module.trackedDevicePosition = InputActionReference.Create(
                actions.FindAction("UI/TrackedDevicePosition", throwIfNotFound: true));
            module.trackedDeviceOrientation = InputActionReference.Create(
                actions.FindAction("UI/TrackedDeviceOrientation", throwIfNotFound: true));

            PrefabUtility.SaveAsPrefabAsset(root, UiRootPrefabPath);
            AssetDatabase.SaveAssets();
            return $"Wired UIRoot InputSystemUIInputModule to {ActionsPath}";
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
