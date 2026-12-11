using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Screens.EventDialog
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

        public void Show(string speaker, string role, string line, string verb, IReadOnlyList<string> options)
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

            SetShown(this.lineText, line);
            SetShown(this.verbText, verb);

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
