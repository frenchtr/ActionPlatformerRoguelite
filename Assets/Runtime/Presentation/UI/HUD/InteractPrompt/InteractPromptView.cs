using TMPro;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings.PendingOfferingBadge;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.InputPrompts;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Style;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.HUD.InteractPrompt
{
    public sealed class InteractPromptView : MonoBehaviour, IInteractPromptView
    {
        private const string InteractAction = "Player/Interact";

        [SerializeField]
        private GameObject root;

        [SerializeField]
        private TMP_Text labelText;

        [SerializeField]
        private InputActionAsset actions;

        private string caption = string.Empty;

        private string shownGroup;

        private bool shown;

        private void Awake()
        {
            if (this.root == null || this.root == this.gameObject)
            {
                var panel = this.transform.Find("Panel");
                this.root = panel != null ? panel.gameObject : this.gameObject;
            }

            this.Hide();
        }

        private void Update()
        {
            if (!this.shown)
            {
                return;
            }

            var group = InputBindingPrompt.NextGroup(
                this.shownGroup,
                Gamepad.current,
                Keyboard.current,
                Mouse.current);
            if (group == this.shownGroup)
            {
                return;
            }

            this.shownGroup = group;
            this.Apply();
        }

        public void Show(string label)
        {
            this.caption = Caption(label);
            this.shown = true;
            this.shownGroup = InputBindingPrompt.NextGroup(
                this.shownGroup,
                Gamepad.current,
                Keyboard.current,
                Mouse.current);
            this.Apply();

            if (this.root != null && !this.root.activeSelf)
            {
                this.root.SetActive(true);
            }
        }

        public void Hide()
        {
            this.shown = false;
            if (this.root != null && this.root.activeSelf)
            {
                this.root.SetActive(false);
            }
        }

        private void Apply()
        {
            if (this.labelText == null)
            {
                return;
            }

            var glyph = InputPromptComposer.Glyph(this.actions, InteractAction, this.shownGroup, vertical: false);
            this.labelText.text = string.IsNullOrEmpty(glyph)
                ? this.caption
                : glyph + "  " + this.caption;
            this.labelText.color = DialogChromePalette.Ink;
        }

        private static string Caption(string label)
        {
            if (string.IsNullOrEmpty(label))
            {
                return string.Empty;
            }

            if (label[0] != '[')
            {
                return label;
            }

            var end = label.IndexOf(']');
            if (end < 0)
            {
                return label;
            }

            var rest = label.Substring(end + 1).TrimStart();
            return rest.Length > 0 ? rest : label;
        }
    }
}
