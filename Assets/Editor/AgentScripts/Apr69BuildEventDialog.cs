#if UNITY_EDITOR
using System.IO;
using System.Reflection;
using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Event;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EventDialog;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.Shop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds the event dialog prefab, nests it on UIRoot, and writes the Lantern Keeper lines onto the Event NPC.
/// </summary>
public static class Apr69BuildEventDialog
{
    private const string PrefabPath = "Assets/Runtime/UI/Screens/EventDialog/EventDialog.prefab";
    private const string UiRootPrefabPath = "Assets/Runtime/UI/UIRoot.prefab";
    private const string UiServicePath = "Assets/Runtime/UI/Framework/UI Service.asset";
    private const string EventScenePath = "Assets/Scenes/Gameplay/Rooms/Event.unity";
    private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    private const string NpcLine =
        "Careful, traveler. The dark here is hungry, and I have only the one light left to burn. Tell me what you carry, and I'll trade you something for it.";

    public static void Run()
    {
        var log = new System.Text.StringBuilder();
        try
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var uiService = AssetDatabase.LoadAssetAtPath<UIService>(UiServicePath);
            if (font == null || uiService == null)
            {
                throw new System.InvalidOperationException(
                    "Missing font or UI Service. font=" + (font != null) + " service=" + (uiService != null));
            }

            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var prefab = BuildPrefab(font, sprite, uiService, log);
            WireUiRoot(prefab, log);
            WireEventNpc(uiService, log);
            AssetDatabase.SaveAssets();
            File.WriteAllText("/tmp/apr69-build.log", log.ToString());
            Debug.Log(log.ToString());
        }
        catch (System.Exception exception)
        {
            File.WriteAllText("/tmp/apr69-build.log", exception.ToString());
            Debug.LogException(exception);
            EditorApplication.Exit(1);
            return;
        }

        EditorApplication.Exit(0);
    }

    private static GameObject BuildPrefab(
        TMP_FontAsset font,
        Sprite sprite,
        UIService uiService,
        System.Text.StringBuilder log)
    {
        var root = new GameObject("EventDialog", typeof(RectTransform));
        var screen = root.AddComponent<EventDialogScreen>();
        var view = root.AddComponent<EventDialogView>();
        SetField(typeof(UIScreen), screen, "id", "EventDialog");
        SetField(typeof(UIScreen), screen, "pausesGameplay", true);
        SetField(screen, "view", view);
        SetField(screen, "uiService", uiService);

        var panel = CreateUiChild(root.transform, "Panel");
        Stretch(panel.GetComponent<RectTransform>());

        var dimmer = CreateUiChild(panel.transform, "Dimmer");
        Stretch(dimmer.GetComponent<RectTransform>());
        var dimmerImage = dimmer.AddComponent<Image>();
        dimmerImage.sprite = sprite;
        dimmerImage.color = new Color(0f, 0f, 0f, 0.65f);
        dimmerImage.raycastTarget = true;

        var window = CreateUiChild(panel.transform, "Window");
        var windowRect = window.GetComponent<RectTransform>();
        windowRect.anchorMin = new Vector2(0.5f, 0.5f);
        windowRect.anchorMax = new Vector2(0.5f, 0.5f);
        windowRect.pivot = new Vector2(0.5f, 0.5f);
        windowRect.sizeDelta = new Vector2(760f, 520f);
        var windowImage = window.AddComponent<Image>();
        windowImage.sprite = sprite;
        windowImage.color = new Color(0.1f, 0.08f, 0.12f, 0.96f);
        windowImage.raycastTarget = true;
        var windowLayout = window.AddComponent<VerticalLayoutGroup>();
        windowLayout.padding = new RectOffset(36, 36, 36, 36);
        windowLayout.spacing = 24f;
        windowLayout.childAlignment = TextAnchor.UpperCenter;
        windowLayout.childControlWidth = true;
        windowLayout.childControlHeight = true;
        windowLayout.childForceExpandWidth = true;
        windowLayout.childForceExpandHeight = false;

        var line = CreateText(window.transform, "Line", font, 26, TextAlignmentOptions.Center, FontStyles.Normal);
        var lineLayout = line.gameObject.AddComponent<LayoutElement>();
        lineLayout.preferredHeight = 180f;
        line.color = new Color(0.95f, 0.93f, 0.88f, 1f);

        var options = CreateUiChild(window.transform, "Options");
        var optionsLayout = options.AddComponent<VerticalLayoutGroup>();
        optionsLayout.spacing = 12f;
        optionsLayout.childAlignment = TextAnchor.UpperCenter;
        optionsLayout.childControlWidth = true;
        optionsLayout.childControlHeight = true;
        optionsLayout.childForceExpandWidth = true;
        optionsLayout.childForceExpandHeight = false;
        var optionsElement = options.AddComponent<LayoutElement>();
        optionsElement.preferredHeight = 240f;

        var buttons = new Button[3];
        var labels = new TMP_Text[3];
        for (var i = 0; i < 3; i++)
        {
            var buttonObject = CreateUiChild(options.transform, "Option" + i);
            var buttonLayout = buttonObject.AddComponent<LayoutElement>();
            buttonLayout.preferredHeight = 72f;
            var image = buttonObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            image.raycastTarget = true;
            var button = buttonObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color(0.24f, 0.2f, 0.32f, 1f);
            colors.highlightedColor = new Color(0.46f, 0.38f, 0.62f, 1f);
            colors.pressedColor = new Color(0.16f, 0.13f, 0.22f, 1f);
            colors.selectedColor = new Color(0.46f, 0.38f, 0.62f, 1f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            var navigation = new Navigation { mode = Navigation.Mode.Vertical };
            button.navigation = navigation;

            var label = CreateText(buttonObject.transform, "Label", font, 22, TextAlignmentOptions.Center, FontStyles.Normal);
            Stretch(label.rectTransform);
            label.raycastTarget = false;
            label.color = Color.white;
            buttons[i] = button;
            labels[i] = label;
        }

        SetField(view, "root", panel);
        SetField(view, "lineText", line);
        SetField(view, "optionButtons", buttons);
        SetField(view, "optionLabels", labels);

        var directory = Path.GetDirectoryName(PrefabPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        log.AppendLine("Saved " + PrefabPath);
        return prefab;
    }

    private static void WireUiRoot(GameObject dialogPrefab, System.Text.StringBuilder log)
    {
        var root = PrefabUtility.LoadPrefabContents(UiRootPrefabPath);
        try
        {
            var uiRoot = root.GetComponent<UIRoot>();
            var existing = root.GetComponentInChildren<EventDialogScreen>(true);
            EventDialogScreen dialog;
            if (existing == null)
            {
                var shop = root.GetComponentInChildren<ShopScreen>(true);
                var parent = shop != null ? shop.transform.parent : root.transform;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(dialogPrefab, parent);
                instance.name = "EventDialog";
                dialog = instance.GetComponent<EventDialogScreen>();
            }
            else
            {
                dialog = existing;
            }

            dialog.gameObject.SetActive(false);
            SetField(uiRoot, "eventDialogScreen", dialog);
            PrefabUtility.SaveAsPrefabAsset(root, UiRootPrefabPath);
            log.AppendLine("Wired EventDialogScreen onto UIRoot.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    private static void WireEventNpc(UIService uiService, System.Text.StringBuilder log)
    {
        var scene = EditorSceneManager.OpenScene(EventScenePath, OpenSceneMode.Single);
        var npc = Object.FindAnyObjectByType<EventNpcInteractable>();
        if (npc == null)
        {
            throw new System.InvalidOperationException("EventNpcInteractable missing in Event.unity.");
        }

        SetField(npc, "uiService", uiService);
        SetField(npc, "npcLine", NpcLine);
        SetField(npc, "optionGrudge", "I carry a grudge.");
        SetField(npc, "optionWound", "I carry a wound.");
        SetField(npc, "optionNothing", "I carry nothing at all.");
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        log.AppendLine("Wired Event NPC dialog copy and UI Service.");
    }

    private static GameObject CreateUiChild(Transform parent, string name)
    {
        var child = new GameObject(name, typeof(RectTransform));
        child.transform.SetParent(parent, false);
        return child;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
    }

    private static TextMeshProUGUI CreateText(
        Transform parent,
        string name,
        TMP_FontAsset font,
        float fontSize,
        TextAlignmentOptions alignment,
        FontStyles style)
    {
        var child = CreateUiChild(parent, name);
        var text = child.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSharedMaterial = font.material;
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.fontStyle = style;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }

    private static void SetField(object target, string fieldName, object value)
    {
        SetField(target.GetType(), target, fieldName, value);
    }

    private static void SetField(System.Type type, object target, string fieldName, object value)
    {
        var cursor = type;
        while (cursor != null)
        {
            var field = cursor.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(target, value);
                return;
            }

            cursor = cursor.BaseType;
        }

        throw new System.MissingFieldException(type.Name, fieldName);
    }
}
#endif
