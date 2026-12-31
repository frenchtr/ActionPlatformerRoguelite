using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.UI.Screens.EventDialog;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Screens.EventDialog
{
    public sealed class EventDialogView : MonoBehaviour, IEventDialogView
    {
        [SerializeField]
        private GameObject root;

        [SerializeField]
        private GameObject speakerRow;

        [SerializeField]
        private TMP_Text speakerText;

        [SerializeField]
        private TMP_Text roleText;

        [SerializeField]
        private TMP_Text lineText;

        [SerializeField]
        private TMP_Text verbText;

        [SerializeField]
        private Button[] optionButtons = Array.Empty<Button>();

        [SerializeField]
        private TMP_Text[] optionLabels = Array.Empty<TMP_Text>();

        private bool visible;
        private RectTransform window;
        private float restingWindowWidth = 880f;
        private bool capturedWindowWidth;
        private GameObject tradeRow;
        private UnityEngine.UI.Image sacrificeIcon;
        private UnityEngine.UI.Image replacementIcon;
        private TMP_Text sacrificeLabel;
        private TMP_Text replacementLabel;
        private TMP_Text promptLabel;

        private const float TradeWindowWidth = 1200f;
        private const float IconSize = 168f;

        public event Action<int> OptionChosen;

        public bool IsVisible => this.visible;

        public Button FirstOption =>
            this.optionButtons != null && this.optionButtons.Length > 0 ? this.optionButtons[0] : null;

        private void Awake()
        {
            this.WireButtons();
            if (this.root == null || this.root == this.gameObject)
            {
                this.root = this.transform.childCount > 0 ? this.transform.GetChild(0).gameObject : null;
            }

            this.Hide();
        }

        public void Show(
            string speaker,
            string role,
            string line,
            string verb,
            IReadOnlyList<string> options,
            EventDialogTrade trade = default)
        {
            var speakerName = speaker ?? string.Empty;
            var speakerRole = role ?? string.Empty;
            SetShown(this.speakerText, speakerName);
            SetShown(this.roleText, speakerRole);
            if (this.speakerRow != null)
            {
                this.speakerRow.SetActive(
                    !string.IsNullOrWhiteSpace(speakerName) || !string.IsNullOrWhiteSpace(speakerRole));
            }

            SetShown(this.lineText, trade.IsShown ? string.Empty : line);
            SetShown(this.verbText, trade.IsShown ? string.Empty : verb);
            this.ShowTrade(trade);

            var count = options != null ? options.Count : 0;
            var buttonCount = this.optionButtons != null ? this.optionButtons.Length : 0;
            var shown = Mathf.Min(count, buttonCount);
            for (var i = 0; i < buttonCount; i++)
            {
                var button = this.optionButtons[i];
                if (button == null)
                {
                    continue;
                }

                var active = i < shown;
                button.gameObject.SetActive(active);
                button.interactable = active;
                if (active && this.optionLabels != null && i < this.optionLabels.Length && this.optionLabels[i] != null)
                {
                    this.optionLabels[i].text = options[i] ?? string.Empty;
                }
            }

            if (this.root != null && this.root != this.gameObject)
            {
                this.root.SetActive(true);
            }

            this.visible = true;
            this.SelectFirstOption();
        }

        public void Hide()
        {
            this.visible = false;
            this.ShowTrade(default);
            if (this.root != null && this.root != this.gameObject)
            {
                this.root.SetActive(false);
            }

            if (this.optionButtons == null)
            {
                return;
            }

            for (var i = 0; i < this.optionButtons.Length; i++)
            {
                var button = this.optionButtons[i];
                if (button == null)
                {
                    continue;
                }

                button.interactable = false;
                var chrome = button.GetComponent<EventDialogOptionChrome>();
                if (chrome != null)
                {
                    chrome.SetSelected(false);
                }
            }
        }

        private static void SetShown(TMP_Text text, string value)
        {
            if (text == null)
            {
                return;
            }

            var shown = !string.IsNullOrWhiteSpace(value);
            text.gameObject.SetActive(shown);
            if (shown)
            {
                text.text = value;
            }
        }

        private void ShowTrade(EventDialogTrade trade)
        {
            this.EnsureWindow();
            if (!trade.IsShown)
            {
                if (this.tradeRow != null)
                {
                    this.tradeRow.SetActive(false);
                }

                this.ApplyWindowWidth(this.restingWindowWidth);
                return;
            }

            this.EnsureTradeRow();
            if (this.tradeRow == null)
            {
                return;
            }

            this.tradeRow.SetActive(true);
            ApplyIcon(this.sacrificeIcon, trade.Sacrifice);
            ApplyIcon(this.replacementIcon, trade.Replacement);
            SetShown(this.sacrificeLabel, trade.SacrificeName);
            SetShown(this.replacementLabel, trade.ReplacementName);
            SetShown(this.promptLabel, trade.Prompt);
            this.ApplyWindowWidth(TradeWindowWidth);
        }

        private void EnsureWindow()
        {
            if (this.window != null)
            {
                return;
            }

            this.window = this.transform.Find("Panel/Window") as RectTransform;
            if (this.window != null && !this.capturedWindowWidth)
            {
                this.restingWindowWidth = this.window.sizeDelta.x;
                this.capturedWindowWidth = true;
            }
        }

        private void ApplyWindowWidth(float width)
        {
            if (this.window == null)
            {
                return;
            }

            var size = this.window.sizeDelta;
            size.x = width;
            this.window.sizeDelta = size;
        }

        private void EnsureTradeRow()
        {
            if (this.tradeRow != null)
            {
                return;
            }

            var body = this.transform.Find("Panel/Window/Body");
            if (body == null)
            {
                return;
            }

            var row = new GameObject("Trade", typeof(RectTransform));
            row.transform.SetParent(body, false);
            var options = body.Find("Options");
            if (options != null)
            {
                row.transform.SetSiblingIndex(options.GetSiblingIndex());
            }

            var column = row.AddComponent<VerticalLayoutGroup>();
            column.spacing = 24f;
            column.childAlignment = TextAnchor.MiddleCenter;
            column.childControlWidth = true;
            column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            var rowLayout = row.AddComponent<LayoutElement>();
            rowLayout.minHeight = 320f;
            rowLayout.preferredHeight = 360f;

            var icons = CreateRow(row.transform, "Icons", 32f);
            var sacrifice = CreateStack(icons.transform, "Sacrifice");
            this.sacrificeIcon = CreatePlate(sacrifice, "SacrificeIcon");
            this.sacrificeLabel = this.CreateCaption(sacrifice, "SacrificeName");
            CreateTradeMark(icons.transform);
            var replacement = CreateStack(icons.transform, "Replacement");
            this.replacementIcon = CreatePlate(replacement, "ReplacementIcon");
            this.replacementLabel = this.CreateCaption(replacement, "ReplacementName");
            this.promptLabel = CreatePrompt(row.transform);

            this.tradeRow = row;
        }

        private static GameObject CreateRow(Transform parent, string name, float spacing)
        {
            var row = new GameObject(name, typeof(RectTransform));
            row.transform.SetParent(parent, false);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var element = row.AddComponent<LayoutElement>();
            element.minHeight = IconSize + 36f;
            element.preferredHeight = IconSize + 36f;
            return row;
        }

        private static Transform CreateStack(Transform parent, string name)
        {
            var stack = new GameObject(name, typeof(RectTransform));
            stack.transform.SetParent(parent, false);
            var layout = stack.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var element = stack.AddComponent<LayoutElement>();
            element.preferredWidth = IconSize;
            element.preferredHeight = IconSize + 36f;
            return stack.transform;
        }

        private static UnityEngine.UI.Image CreatePlate(Transform parent, string iconName)
        {
            var plateObject = new GameObject("Plate", typeof(RectTransform));
            plateObject.transform.SetParent(parent, false);
            var plate = plateObject.AddComponent<UnityEngine.UI.Image>();
            plate.color = EventDialogPalette.EmberDeep;
            plate.raycastTarget = false;
            var plateLayout = plateObject.AddComponent<LayoutElement>();
            plateLayout.preferredWidth = IconSize;
            plateLayout.preferredHeight = IconSize;
            plateLayout.minWidth = IconSize;
            plateLayout.minHeight = IconSize;

            var iconObject = new GameObject(iconName, typeof(RectTransform));
            iconObject.transform.SetParent(plateObject.transform, false);
            var iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0.12f, 0.12f);
            iconRect.anchorMax = new Vector2(0.88f, 0.88f);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            var icon = iconObject.AddComponent<UnityEngine.UI.Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            return icon;
        }

        private TMP_Text CreateCaption(Transform parent, string name)
        {
            var caption = CreateText(parent, name, 18f, EventDialogPalette.InkDim, FontStyles.Normal);
            var element = caption.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 28f;
            element.minHeight = 28f;
            return caption;
        }

        private TMP_Text CreatePrompt(Transform parent)
        {
            var prompt = CreateText(parent, "Prompt", 32f, EventDialogPalette.Ink, FontStyles.Bold);
            var element = prompt.gameObject.AddComponent<LayoutElement>();
            element.preferredHeight = 48f;
            element.minHeight = 48f;
            return prompt;
        }

        private TMP_Text CreateText(Transform parent, string name, float size, Color color, FontStyles style)
        {
            var textObject = new GameObject(name, typeof(RectTransform));
            textObject.transform.SetParent(parent, false);
            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.font = this.lineText != null ? this.lineText.font : text.font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private static void CreateTradeMark(Transform parent)
        {
            var markObject = new GameObject("TradeIcon", typeof(RectTransform));
            markObject.transform.SetParent(parent, false);
            var mark = markObject.AddComponent<UnityEngine.UI.Image>();
            mark.sprite = EventDialogTradeMark.Sprite;
            mark.preserveAspect = true;
            mark.raycastTarget = false;
            mark.color = EventDialogPalette.Ember;
            var element = markObject.AddComponent<LayoutElement>();
            element.preferredWidth = 96f;
            element.preferredHeight = 96f;
            element.minWidth = 96f;
            element.minHeight = 96f;
        }

        private static void ApplyIcon(UnityEngine.UI.Image icon, Sprite sprite)
        {
            if (icon == null)
            {
                return;
            }

            icon.sprite = sprite;
            icon.enabled = sprite != null;
        }

        private void WireButtons()
        {
            if (this.optionButtons == null)
            {
                return;
            }

            var navigation = new Navigation
            {
                mode = Navigation.Mode.Vertical,
            };

            for (var i = 0; i < this.optionButtons.Length; i++)
            {
                var index = i;
                var button = this.optionButtons[i];
                if (button == null)
                {
                    continue;
                }

                button.navigation = navigation;
                button.onClick.AddListener(() => this.OptionChosen?.Invoke(index));
            }
        }

        private void SelectFirstOption()
        {
            var button = this.FirstOption;
            if (button == null || !button.gameObject.activeInHierarchy)
            {
                return;
            }

            this.SetOptionSelected(0);
            var eventSystem = EventSystem.current;
            if (eventSystem == null || !button.gameObject.activeInHierarchy)
            {
                return;
            }

            eventSystem.SetSelectedGameObject(button.gameObject);
        }

        private void SetOptionSelected(int selectedIndex)
        {
            if (this.optionButtons == null)
            {
                return;
            }

            for (var i = 0; i < this.optionButtons.Length; i++)
            {
                var button = this.optionButtons[i];
                if (button == null)
                {
                    continue;
                }

                var chrome = button.GetComponent<EventDialogOptionChrome>();
                if (chrome != null)
                {
                    chrome.SetSelected(i == selectedIndex);
                }
            }
        }
    }
}
