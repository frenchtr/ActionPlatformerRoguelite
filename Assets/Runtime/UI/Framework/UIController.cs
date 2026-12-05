using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    public sealed class UIController
    {
        public const string UiInputLockReason = "ui";

        private readonly IReadOnlyDictionary<UILayerId, UILayer> layers;
        private readonly IGameplayInputGate inputGate;
        private readonly Action<bool> onUiPauseChanged;
        private readonly Stack<UIScreen> overlayStack = new();
        private UIScreen activeScreen;
        private float timeScaleBeforePause = 1f;
        private bool isPausedByUi;
        private bool isInputLockedByUi;
        private bool systemContentActive;

        public UIController(
            IReadOnlyDictionary<UILayerId, UILayer> layers,
            IGameplayInputGate inputGate = null,
            Action<bool> onUiPauseChanged = null)
        {
            this.layers = layers ?? throw new ArgumentNullException(nameof(layers));
            this.inputGate = inputGate;
            this.onUiPauseChanged = onUiPauseChanged;
            this.RefreshLayerRaycasters();
        }

        public UIScreen ActiveScreen => this.activeScreen;

        public int OverlayCount => this.overlayStack.Count;

        public bool SystemContentActive => this.systemContentActive;

        /// <summary>
        /// Enables the System layer raycaster while always-on-top content (e.g. developer console) is interactive.
        /// Does not pause gameplay or push the UI input lock — callers own those policies.
        /// </summary>
        public void SetSystemContentActive(bool active)
        {
            if (this.systemContentActive == active)
            {
                return;
            }

            this.systemContentActive = active;
            this.RefreshLayerRaycasters();
        }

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
            UIScreenFocus.SelectFirst(screen);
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
            UIScreenFocus.Clear();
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
            UIScreenFocus.SelectFirst(screen);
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
            UIScreenFocus.Clear();
            if (this.overlayStack.Count > 0)
            {
                UIScreenFocus.SelectFirst(this.overlayStack.Peek());
            }
            else if (this.activeScreen != null)
            {
                UIScreenFocus.SelectFirst(this.activeScreen);
            }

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
            this.SetLayerRaycaster(UILayerId.System, this.systemContentActive);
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
                this.timeScaleBeforePause = Time.timeScale;
                Time.timeScale = 0f;
                this.isPausedByUi = true;
                this.onUiPauseChanged?.Invoke(true);
            }
            else if (!shouldPause && this.isPausedByUi)
            {
                Time.timeScale = this.timeScaleBeforePause;
                this.isPausedByUi = false;
                this.onUiPauseChanged?.Invoke(false);
            }

            if (this.inputGate == null)
            {
                return;
            }

            if (shouldPause && !this.isInputLockedByUi)
            {
                this.inputGate.PushLock(UiInputLockReason);
                this.isInputLockedByUi = true;
            }
            else if (!shouldPause && this.isInputLockedByUi)
            {
                this.inputGate.PopLock(UiInputLockReason);
                this.isInputLockedByUi = false;
            }
        }
    }
}
