using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    public sealed class UIController
    {
        private readonly IReadOnlyDictionary<UILayerId, UILayer> layers;
        private readonly Stack<UIScreen> overlayStack = new();
        private UIScreen activeScreen;
        private float timeScaleBeforePause = 1f;
        private bool isPausedByUi;

        public UIController(IReadOnlyDictionary<UILayerId, UILayer> layers)
        {
            this.layers = layers ?? throw new ArgumentNullException(nameof(layers));
            this.RefreshLayerRaycasters();
        }

        public UIScreen ActiveScreen => this.activeScreen;

        public int OverlayCount => this.overlayStack.Count;

        public void Show(UIScreen screen)
        {
            if (screen == null)
            {
                throw new ArgumentNullException(nameof(screen));
            }

            if (this.activeScreen == screen)
            {
                return;
            }

            if (this.activeScreen != null)
            {
                this.activeScreen.HideInternal();
            }

            this.AttachToLayer(screen, UILayerId.Screens);
            this.activeScreen = screen;
            screen.ShowInternal();
            this.RefreshLayerRaycasters();
            this.RefreshPause();
        }

        public void Hide()
        {
            if (this.activeScreen == null)
            {
                return;
            }

            this.activeScreen.HideInternal();
            this.activeScreen = null;
            this.RefreshLayerRaycasters();
            this.RefreshPause();
        }

        public void Replace(UIScreen screen)
        {
            this.Show(screen);
        }

        public void PushOverlay(UIScreen screen)
        {
            if (screen == null)
            {
                throw new ArgumentNullException(nameof(screen));
            }

            if (this.overlayStack.Contains(screen))
            {
                return;
            }

            this.AttachToLayer(screen, UILayerId.Overlays);
            this.overlayStack.Push(screen);
            screen.ShowInternal();
            this.RefreshLayerRaycasters();
            this.RefreshPause();
        }

        public UIScreen PopOverlay()
        {
            if (this.overlayStack.Count == 0)
            {
                return null;
            }

            var top = this.overlayStack.Pop();
            top.HideInternal();
            this.RefreshLayerRaycasters();
            this.RefreshPause();
            return top;
        }

        public bool PopOverlay(UIScreen screen)
        {
            if (screen == null || this.overlayStack.Count == 0)
            {
                return false;
            }

            if (this.overlayStack.Peek() != screen)
            {
                return false;
            }

            this.PopOverlay();
            return true;
        }

        private void AttachToLayer(UIScreen screen, UILayerId layerId)
        {
            if (!this.layers.TryGetValue(layerId, out var layer) || layer == null)
            {
                throw new InvalidOperationException($"UI layer '{layerId}' is not registered.");
            }

            layer.Attach((RectTransform)screen.transform);
        }

        private void RefreshLayerRaycasters()
        {
            this.SetLayerRaycaster(UILayerId.HUD, true);
            this.SetLayerRaycaster(UILayerId.Screens, this.activeScreen != null);
            this.SetLayerRaycaster(UILayerId.Overlays, this.overlayStack.Count > 0);
            this.SetLayerRaycaster(UILayerId.Background, false);
            this.SetLayerRaycaster(UILayerId.System, false);
        }

        private void SetLayerRaycaster(UILayerId id, bool enabled)
        {
            if (this.layers.TryGetValue(id, out var layer) && layer != null)
            {
                layer.SetRaycasterEnabled(enabled);
            }
        }

        private void RefreshPause()
        {
            var shouldPause = this.activeScreen != null && this.activeScreen.PausesGameplay;
            if (!shouldPause)
            {
                foreach (var overlay in this.overlayStack)
                {
                    if (overlay != null && overlay.PausesGameplay)
                    {
                        shouldPause = true;
                        break;
                    }
                }
            }

            if (shouldPause && !this.isPausedByUi)
            {
                // Never remember 0 — RunSummary (and similar) can already have zeroed
                // timeScale before PushOverlay, which would permanently stick the game.
                this.timeScaleBeforePause = Time.timeScale > 0f ? Time.timeScale : 1f;
                Time.timeScale = 0f;
                this.isPausedByUi = true;
            }
            else if (!shouldPause && this.isPausedByUi)
            {
                Time.timeScale = this.timeScaleBeforePause > 0f ? this.timeScaleBeforePause : 1f;
                this.isPausedByUi = false;
            }
        }
    }
}
