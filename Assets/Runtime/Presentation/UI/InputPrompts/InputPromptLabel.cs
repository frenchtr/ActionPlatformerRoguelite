using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings.PendingOfferingBadge;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.InputPrompts
{
    public enum InputPromptTone
    {
        Ink = 0,
        Ember = 1,
        InkDim = 2,
    }

    /// <summary>
    /// Writes a glyph prompt into a text label and keeps it on the device in use.
    /// Button rows that already run DialogOptionChrome leave color to that chrome.
    /// </summary>
    public sealed class InputPromptLabel : MonoBehaviour
    {
        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private PromptSlot[] slots = System.Array.Empty<PromptSlot>();

        [SerializeField]
        private TMP_Text label;

        [SerializeField]
        private bool glyphFirst = true;

        [SerializeField]
        private InputPromptTone tone = InputPromptTone.Ink;

        [SerializeField]
        private bool applyTone = true;

        private string shownGroup;

        private string shownText;

        private void Awake()
        {
            if (this.label == null)
            {
                this.label = this.GetComponent<TMP_Text>();
            }
        }

        private void OnEnable()
        {
            this.shownGroup = null;
            this.Refresh();
        }

        private void Update()
        {
            this.Refresh();
        }

        private void Refresh()
        {
            var group = InputBindingPrompt.NextGroup(
                this.shownGroup,
                Gamepad.current,
                Keyboard.current,
                Mouse.current);
            var text = InputPromptComposer.Line(this.actions, group, this.slots, this.glyphFirst);
            if (group == this.shownGroup && text == this.shownText)
            {
                return;
            }

            this.shownGroup = group;
            this.shownText = text;
            if (this.label == null)
            {
                return;
            }

            this.label.text = text;
            if (this.applyTone)
            {
                this.label.color = ColorFor(this.tone);
            }
        }

        private static Color ColorFor(InputPromptTone promptTone)
        {
            switch (promptTone)
            {
                case InputPromptTone.Ember:
                    return DialogChromePalette.Ember;
                case InputPromptTone.InkDim:
                    return DialogChromePalette.InkDim;
                default:
                    return DialogChromePalette.Ink;
            }
        }
    }
}
