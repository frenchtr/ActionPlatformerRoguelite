using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest
{
    /// <summary>
    /// Always-on watch controls: start, pause, 1x, 2x, 4x, 10x, god mode, and run again.
    /// Built in code so a play session does not need a scene prefab.
    /// </summary>
    public sealed class PlaytestWatchPanel : MonoBehaviour
    {
        private static readonly Color IdleColor = new(0.16f, 0.17f, 0.2f, 0.94f);
        private static readonly Color ActiveColor = new(0.86f, 0.55f, 0.16f, 1f);
        private static readonly float[] Scales = { 0f, 1f, 2f, 4f, 10f };

        private Image[] scaleImages = Array.Empty<Image>();
        private Text statusText;
        private Text godText;
        private Text againText;
        private bool godMode;
        private bool runAgain;

        public event Action StartChosen;
        public event Action<float> ScaleChosen;
        public event Action<bool> GodChanged;
        public event Action<bool> RunAgainChanged;
        public event Action StopChosen;

        public static PlaytestWatchPanel Create(Transform parent)
        {
            var root = new GameObject("PlaytestWatchPanel", typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(12f, -12f);
            rect.sizeDelta = new Vector2(942f, 40f);

            var background = root.AddComponent<Image>();
            background.color = new Color(0.05f, 0.06f, 0.08f, 0.88f);
            background.raycastTarget = true;

            var panel = root.AddComponent<PlaytestWatchPanel>();
            panel.Build(rect);
            return panel;
        }

        public void SetActiveScale(float scale)
        {
            for (var i = 0; i < this.scaleImages.Length && i < Scales.Length; i++)
            {
                var image = this.scaleImages[i];
                if (image == null)
                {
                    continue;
                }

                image.color = Mathf.Approximately(Scales[i], scale) ? ActiveColor : IdleColor;
            }
        }

        public void SetStatus(string text)
        {
            if (this.statusText != null)
            {
                this.statusText.text = text ?? string.Empty;
            }
        }

        public void SetGodMode(bool enabled)
        {
            this.godMode = enabled;
            if (this.godText != null)
            {
                this.godText.text = enabled ? "God on" : "God";
            }
        }

        public void SetRunAgain(bool enabled)
        {
            this.runAgain = enabled;
            if (this.againText != null)
            {
                this.againText.text = enabled ? "Again on" : "Again";
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                this.ScaleChosen?.Invoke(1f);
            }
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                this.ScaleChosen?.Invoke(2f);
            }
            else if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame)
            {
                this.ScaleChosen?.Invoke(4f);
            }
            else if (keyboard.digit9Key.wasPressedThisFrame || keyboard.numpad9Key.wasPressedThisFrame)
            {
                this.ScaleChosen?.Invoke(10f);
            }
            else if (keyboard.digit0Key.wasPressedThisFrame
                || keyboard.numpad0Key.wasPressedThisFrame
                || keyboard.pKey.wasPressedThisFrame)
            {
                this.ScaleChosen?.Invoke(0f);
            }

            if (keyboard.gKey.wasPressedThisFrame)
            {
                this.SetGodMode(!this.godMode);
                this.GodChanged?.Invoke(this.godMode);
            }
        }

        private void Build(RectTransform rect)
        {
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var start = CreateButton(rect, "Start", font, new Vector2(8f, -6f), new Vector2(72f, 28f));
            start.onClick.AddListener(() => this.StartChosen?.Invoke());

            this.scaleImages = new Image[Scales.Length];
            var labels = new[] { "Pause", "1x", "2x", "4x", "10x" };
            for (var i = 0; i < Scales.Length; i++)
            {
                var scale = Scales[i];
                var button = CreateButton(rect, labels[i], font, new Vector2(88f + (i * 78f), -6f), new Vector2(72f, 28f));
                this.scaleImages[i] = button.GetComponent<Image>();
                button.onClick.AddListener(() => this.ScaleChosen?.Invoke(scale));
            }

            var god = CreateButton(rect, "God", font, new Vector2(480f, -6f), new Vector2(84f, 28f));
            this.godText = god.GetComponentInChildren<Text>();
            god.onClick.AddListener(this.OnGodClicked);

            var again = CreateButton(rect, "Again", font, new Vector2(572f, -6f), new Vector2(92f, 28f));
            this.againText = again.GetComponentInChildren<Text>();
            again.onClick.AddListener(this.OnAgainClicked);

            var stop = CreateButton(rect, "Stop", font, new Vector2(672f, -6f), new Vector2(72f, 28f));
            stop.onClick.AddListener(() => this.StopChosen?.Invoke());

            var statusGo = new GameObject("Status", typeof(RectTransform), typeof(Text));
            var statusRect = (RectTransform)statusGo.transform;
            statusRect.SetParent(rect, false);
            statusRect.anchorMin = new Vector2(0f, 1f);
            statusRect.anchorMax = new Vector2(0f, 1f);
            statusRect.pivot = new Vector2(0f, 1f);
            statusRect.anchoredPosition = new Vector2(752f, -6f);
            statusRect.sizeDelta = new Vector2(180f, 28f);
            this.statusText = statusGo.GetComponent<Text>();
            this.statusText.font = font;
            this.statusText.fontSize = 13;
            this.statusText.alignment = TextAnchor.MiddleLeft;
            this.statusText.color = Color.white;
            this.statusText.raycastTarget = false;
            this.statusText.text = "Playing 1x";
            this.SetActiveScale(1f);
        }

        private void OnGodClicked()
        {
            this.SetGodMode(!this.godMode);
            this.GodChanged?.Invoke(this.godMode);
        }

        private void OnAgainClicked()
        {
            this.SetRunAgain(!this.runAgain);
            this.RunAgainChanged?.Invoke(this.runAgain);
        }

        private static Button CreateButton(RectTransform parent, string label, Font font, Vector2 position, Vector2 size)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var image = go.GetComponent<Image>();
            image.color = IdleColor;
            var button = go.GetComponent<Button>();
            button.targetGraphic = image;

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            var textRect = (RectTransform)textGo.transform;
            textRect.SetParent(rect, false);
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            var text = textGo.GetComponent<Text>();
            text.font = font;
            text.fontSize = 14;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            text.text = label;
            return button;
        }
    }
}
