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
using Object = UnityEngine.Object;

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
    private const string PlatePath = "Assets/Runtime/UI/Screens/EventDialog/Plate.png";
    private const string SquarePath = "Assets/Runtime/UI/Screens/EventDialog/Square.png";
    private const string CirclePath = "Assets/Runtime/UI/Screens/EventDialog/Circle.png";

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

            var plate = SaveSprite(PlatePath, 32, 6);
            var square = SaveSprite(SquarePath, 8, 0);
            var circle = SaveSprite(CirclePath, 16, 8);
            var prefab = BuildPrefab(font, plate, square, circle, uiService, log);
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
        Sprite plate,
        Sprite square,
        Sprite circle,
        UIService uiService,
        System.Text.StringBuilder log)
    {
        var root = new GameObject("EventDialog", typeof(RectTransform));
        Stretch(root.GetComponent<RectTransform>());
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
        dimmerImage.sprite = square;
        dimmerImage.color = EventDialogPalette.Dimmer;
        dimmerImage.raycastTarget = true;

        var window = CreateUiChild(panel.transform, "Window");
        var windowRect = window.GetComponent<RectTransform>();
        windowRect.anchorMin = new Vector2(0.5f, 0f);
        windowRect.anchorMax = new Vector2(0.5f, 0f);
        windowRect.pivot = new Vector2(0.5f, 0f);
        windowRect.anchoredPosition = new Vector2(0f, 48f);
        windowRect.sizeDelta = new Vector2(880f, 420f);
        var windowImage = window.AddComponent<Image>();
        windowImage.sprite = plate;
        windowImage.type = Image.Type.Sliced;
        windowImage.color = EventDialogPalette.Panel;
        windowImage.raycastTarget = true;
        var windowLayout = window.AddComponent<VerticalLayoutGroup>();
        windowLayout.padding = new RectOffset(0, 0, 0, 0);
        windowLayout.spacing = 0f;
        windowLayout.childAlignment = TextAnchor.UpperCenter;
        windowLayout.childControlWidth = true;
        windowLayout.childControlHeight = true;
        windowLayout.childForceExpandWidth = true;
        windowLayout.childForceExpandHeight = false;
        var fitter = window.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var rim = CreateUiChild(window.transform, "EmberRim");
        var rimImage = rim.AddComponent<Image>();
        rimImage.sprite = square;
        rimImage.color = EventDialogPalette.Ember;
        rimImage.raycastTarget = false;
        var rimElement = rim.AddComponent<LayoutElement>();
        rimElement.preferredHeight = 3f;
        rimElement.flexibleWidth = 1f;

        var body = CreateUiChild(window.transform, "Body");
        var bodyLayout = body.AddComponent<VerticalLayoutGroup>();
        bodyLayout.padding = new RectOffset(28, 28, 22, 18);
        bodyLayout.spacing = 16f;
        bodyLayout.childAlignment = TextAnchor.UpperLeft;
        bodyLayout.childControlWidth = true;
        bodyLayout.childControlHeight = true;
        bodyLayout.childForceExpandWidth = true;
        bodyLayout.childForceExpandHeight = false;

        var speaker = CreateUiChild(body.transform, "Speaker");
        var speakerLayout = speaker.AddComponent<HorizontalLayoutGroup>();
        speakerLayout.spacing = 14f;
        speakerLayout.childAlignment = TextAnchor.MiddleLeft;
        speakerLayout.childControlWidth = true;
        speakerLayout.childControlHeight = true;
        speakerLayout.childForceExpandWidth = false;
        speakerLayout.childForceExpandHeight = false;
        BuildLantern(speaker.transform, square, circle);

        var nameBlock = CreateUiChild(speaker.transform, "Name");
        var nameLayout = nameBlock.AddComponent<VerticalLayoutGroup>();
        nameLayout.spacing = 2f;
        nameLayout.childAlignment = TextAnchor.MiddleLeft;
        nameLayout.childControlWidth = true;
        nameLayout.childControlHeight = true;
        nameLayout.childForceExpandWidth = false;
        nameLayout.childForceExpandHeight = false;
        var name = CreateText(nameBlock.transform, "Speaker", font, 22, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        name.text = "The Lantern Keeper";
        name.color = EventDialogPalette.Ink;
        name.textWrappingMode = TextWrappingModes.NoWrap;
        var role = CreateText(nameBlock.transform, "Role", font, 13, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        role.text = "One light left";
        role.color = EventDialogPalette.Ember;
        role.textWrappingMode = TextWrappingModes.NoWrap;

        var line = CreateText(body.transform, "Line", font, 22, TextAlignmentOptions.TopLeft, FontStyles.Italic);
        line.color = EventDialogPalette.Ink;
        line.text = NpcLine;
        line.lineSpacing = 6f;

        var options = CreateUiChild(body.transform, "Options");
        var optionsLayout = options.AddComponent<VerticalLayoutGroup>();
        optionsLayout.spacing = 10f;
        optionsLayout.childAlignment = TextAnchor.UpperCenter;
        optionsLayout.childControlWidth = true;
        optionsLayout.childControlHeight = true;
        optionsLayout.childForceExpandWidth = true;
        optionsLayout.childForceExpandHeight = false;

        var choiceCopy = new[] { "I carry a grudge.", "I carry a wound.", "I carry nothing at all." };
        var buttons = new Button[3];
        var labels = new TMP_Text[3];
        for (var i = 0; i < 3; i++)
        {
            var built = BuildOption(options.transform, plate, square, font, choiceCopy[i]);
            buttons[i] = built.Button;
            labels[i] = built.Label;
        }

        var hints = CreateUiChild(body.transform, "Hints");
        var hintsLayout = hints.AddComponent<HorizontalLayoutGroup>();
        hintsLayout.padding = new RectOffset(0, 0, 6, 0);
        hintsLayout.childAlignment = TextAnchor.MiddleLeft;
        hintsLayout.childControlWidth = true;
        hintsLayout.childControlHeight = true;
        hintsLayout.childForceExpandWidth = false;
        hintsLayout.childForceExpandHeight = false;
        var rule = CreateText(hints.transform, "Rule", font, 13, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        rule.text = "Choose one. You cannot walk away.";
        rule.color = EventDialogPalette.InkDim;
        rule.textWrappingMode = TextWrappingModes.NoWrap;
        var spacer = CreateUiChild(hints.transform, "Spacer");
        var spacerElement = spacer.AddComponent<LayoutElement>();
        spacerElement.flexibleWidth = 1f;
        var hint = CreateText(hints.transform, "Hint", font, 13, TextAlignmentOptions.MidlineRight, FontStyles.Normal);
        hint.text = "Up/Down move     A confirm";
        hint.color = EventDialogPalette.Ember;
        hint.textWrappingMode = TextWrappingModes.NoWrap;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(windowRect);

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
            Transform parent;
            var sibling = 0;
            if (existing != null)
            {
                parent = existing.transform.parent;
                sibling = existing.transform.GetSiblingIndex();
                Object.DestroyImmediate(existing.gameObject);
            }
            else
            {
                var shop = root.GetComponentInChildren<ShopScreen>(true);
                parent = shop != null ? shop.transform.parent : root.transform;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(dialogPrefab, parent);
            instance.name = "EventDialog";
            instance.transform.SetSiblingIndex(sibling);
            Stretch(instance.GetComponent<RectTransform>());
            var dialog = instance.GetComponent<EventDialogScreen>();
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

    private readonly struct BuiltOption
    {
        public BuiltOption(Button button, TMP_Text label)
        {
            this.Button = button;
            this.Label = label;
        }

        public Button Button { get; }

        public TMP_Text Label { get; }
    }

    private static BuiltOption BuildOption(Transform parent, Sprite plate, Sprite square, TMP_FontAsset font, string copy)
    {
        var buttonObject = CreateUiChild(parent, "Option");
        var element = buttonObject.AddComponent<LayoutElement>();
        element.preferredHeight = 52f;
        var layout = buttonObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(14, 16, 14, 14);
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        var stroke = CreateUiChild(buttonObject.transform, "Stroke");
        IgnoreLayout(stroke);
        var strokeRect = stroke.GetComponent<RectTransform>();
        Stretch(strokeRect);
        strokeRect.offsetMin = new Vector2(-1f, -1f);
        strokeRect.offsetMax = new Vector2(1f, 1f);
        var strokeImage = stroke.AddComponent<Image>();
        strokeImage.sprite = plate;
        strokeImage.type = Image.Type.Sliced;
        strokeImage.color = EventDialogPalette.Hairline;
        strokeImage.raycastTarget = false;
        stroke.SetActive(false);

        var fill = CreateUiChild(buttonObject.transform, "Fill");
        IgnoreLayout(fill);
        Stretch(fill.GetComponent<RectTransform>());
        var fillImage = fill.AddComponent<Image>();
        fillImage.sprite = plate;
        fillImage.type = Image.Type.Sliced;
        fillImage.color = Color.white;
        fillImage.raycastTarget = true;

        var button = buttonObject.AddComponent<Button>();
        button.targetGraphic = fillImage;
        var colors = button.colors;
        colors.normalColor = EventDialogPalette.Option;
        colors.highlightedColor = EventDialogPalette.OptionHover;
        colors.pressedColor = EventDialogPalette.OptionSelected;
        colors.selectedColor = EventDialogPalette.OptionSelected;
        colors.disabledColor = EventDialogPalette.Option;
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.Vertical };

        var accent = CreateUiChild(buttonObject.transform, "Accent");
        var accentElement = accent.AddComponent<LayoutElement>();
        accentElement.preferredWidth = 3f;
        accentElement.preferredHeight = 22f;
        var accentImage = accent.AddComponent<Image>();
        accentImage.sprite = square;
        accentImage.color = EventDialogPalette.Option;
        accentImage.raycastTarget = false;

        var label = CreateText(buttonObject.transform, "Label", font, 20, TextAlignmentOptions.MidlineLeft, FontStyles.Normal);
        label.text = copy;
        label.color = EventDialogPalette.InkDim;
        var labelElement = label.gameObject.AddComponent<LayoutElement>();
        labelElement.flexibleWidth = 1f;

        var confirm = CreateUiChild(buttonObject.transform, "Confirm");
        var confirmElement = confirm.AddComponent<LayoutElement>();
        confirmElement.preferredWidth = 28f;
        confirmElement.preferredHeight = 26f;
        confirmElement.flexibleWidth = 0f;
        var confirmImage = confirm.AddComponent<Image>();
        confirmImage.sprite = plate;
        confirmImage.type = Image.Type.Sliced;
        confirmImage.color = EventDialogPalette.EmberDeep;
        confirmImage.raycastTarget = false;
        var confirmLayout = confirm.AddComponent<HorizontalLayoutGroup>();
        confirmLayout.padding = new RectOffset(8, 8, 3, 3);
        confirmLayout.childAlignment = TextAnchor.MiddleCenter;
        confirmLayout.childControlWidth = true;
        confirmLayout.childControlHeight = true;
        var key = CreateText(confirm.transform, "Key", font, 13, TextAlignmentOptions.Center, FontStyles.Normal);
        key.text = "A";
        key.color = EventDialogPalette.Ink;
        confirm.SetActive(false);

        var chrome = buttonObject.AddComponent<EventDialogOptionChrome>();
        SetField(chrome, "stroke", strokeImage);
        SetField(chrome, "accent", accentImage);
        SetField(chrome, "confirm", confirm);
        SetField(chrome, "label", label);
        return new BuiltOption(button, label);
    }

    private static void BuildLantern(Transform parent, Sprite square, Sprite circle)
    {
        var lantern = CreateUiChild(parent, "Lantern");
        var layout = lantern.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 1f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        var element = lantern.AddComponent<LayoutElement>();
        element.preferredWidth = 18f;
        element.preferredHeight = 34f;
        AddSwatch(lantern.transform, "Hook", square, EventDialogPalette.Ember, 2f, 4f);
        AddSwatch(lantern.transform, "Cap", square, EventDialogPalette.Ink, 16f, 2f);
        var glass = CreateUiChild(lantern.transform, "Glass");
        var glassImage = glass.AddComponent<Image>();
        glassImage.sprite = square;
        glassImage.color = EventDialogPalette.Ink;
        glassImage.raycastTarget = false;
        var glassElement = glass.AddComponent<LayoutElement>();
        glassElement.preferredWidth = 18f;
        glassElement.preferredHeight = 16f;
        var glassLayout = glass.AddComponent<VerticalLayoutGroup>();
        glassLayout.childAlignment = TextAnchor.MiddleCenter;
        glassLayout.childControlWidth = true;
        glassLayout.childControlHeight = true;
        glassLayout.childForceExpandWidth = false;
        glassLayout.childForceExpandHeight = false;
        AddSwatch(glass.transform, "Flame", circle, EventDialogPalette.Ember, 8f, 8f);
        AddSwatch(lantern.transform, "Base", square, EventDialogPalette.Ink, 12f, 4f);
    }

    private static void AddSwatch(Transform parent, string name, Sprite sprite, Color color, float width, float height)
    {
        var swatch = CreateUiChild(parent, name);
        var image = swatch.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        var element = swatch.AddComponent<LayoutElement>();
        element.preferredWidth = width;
        element.preferredHeight = height;
    }

    private static Sprite SaveSprite(string path, int size, int radius)
    {
        var pixels = new Color32[size * size];
        var radiusSquared = radius * radius;
        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var inside = radius <= 0 || InRoundedRect(x, y, size, radius, radiusSquared);
                pixels[(y * size) + x] = inside
                    ? new Color32(255, 255, 255, 255)
                    : new Color32(255, 255, 255, 0);
            }
        }

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply();
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spritePixelsPerUnit = 100f;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spriteBorder = new Vector4(radius, radius, radius, radius);
        importer.SaveAndReimport();
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null)
        {
            throw new System.InvalidOperationException("Failed to import " + path);
        }

        return sprite;
    }

    private static bool InRoundedRect(int x, int y, int size, int radius, int radiusSquared)
    {
        var left = x < radius;
        var right = x >= size - radius;
        var bottom = y < radius;
        var top = y >= size - radius;
        if (!left && !right || !bottom && !top)
        {
            return true;
        }

        var centerX = left ? radius : size - radius - 1;
        var centerY = bottom ? radius : size - radius - 1;
        var dx = x - centerX;
        var dy = y - centerY;
        return (dx * dx) + (dy * dy) <= radiusSquared;
    }

    private static void IgnoreLayout(GameObject child)
    {
        var element = child.AddComponent<LayoutElement>();
        element.ignoreLayout = true;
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
