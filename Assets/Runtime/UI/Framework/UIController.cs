using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Framework
{
    public sealed class UIController
    {
        public const string UiInputLockReason = "ui";

        private readonly IReadOnlyDictionary<UILayerId, UILayer> layers;
        private readonly TimeClock clock;
        private readonly IGameplayInputGate inputGate;
        private readonly Action<bool> onUiPauseChanged;
        private readonly Stack<UIScreen> overlayStack = new();
        private UIScreen activeScreen;
        private ITimeScope runningScope;
        private ITimeScope pauseScope;
        private bool isInputLockedByUi;
        private bool systemContentActive;

        public UIController(
            IReadOnlyDictionary<UILayerId, UILayer> layers,
            TimeClock clock,
            IGameplayInputGate inputGate = null,
            Action<bool> onUiPauseChanged = null)
        {
            this.layers = layers ?? throw new ArgumentNullException(nameof(layers));
            this.clock = clock;
            this.inputGate = inputGate;
            this.onUiPauseChanged = onUiPauseChanged;
            this.RefreshLayerRaycasters();
        }

        public UIScreen ActiveScreen => this.activeScreen;

        public int OverlayCount => this.overlayStack.Count;

        public bool SystemContentActive => this.systemContentActive;

        /// <summary>
        /// Gameplay speed while no pausing screen is up, or the product of every composed scope
        /// except the pause scope while one is. A pause scale of 0 cannot be divided out of the live product.
        /// </summary>
        public float UnpausedTimeScale
        {
            get
            {
                if (this.clock == null)
                {
                    return UnityEngine.Time.timeScale;
                }

                return this.pauseScope != null
                    ? this.clock.ScaleWithout(this.pauseScope)
                    : this.clock.Scale;
            }
        }

        internal bool HasGameplayClock => this.clock != null;

        /// <summary>
        /// Scale of the running-speed scope. 1 when that scope has not been created.
        /// Other composed scopes, including pause and hitstop, are not included.
        /// </summary>
        internal float RunningTimeScale => this.runningScope != null ? this.runningScope.Scale : 1f;

        /// <summary>
        /// Sets the running-speed scope. A pausing screen keeps the world at 0
        /// and the running speed remains when that screen closes.
        /// </summary>
        public void SetUnpausedTimeScale(float scale)
        {
            if (this.clock == null)
            {
                return;
            }

            if (scale < 0f)
            {
                scale = 0f;
            }

            this.runningScope ??= this.clock.CreateScope(scale);
            this.runningScope.SetScale(scale);
        }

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
            var menuOpen = this.activeScreen != null || this.overlayStack.Count > 0;
            this.SetLayerRaycaster(UILayerId.HUD, !menuOpen);
            this.SetLayerRaycaster(UILayerId.Screens, this.activeScreen != null);
            this.SetLayerRaycaster(UILayerId.Overlays, this.overlayStack.Count > 0);
            this.SetLayerRaycaster(UILayerId.Background, false);
            this.SetLayerRaycaster(UILayerId.System, this.systemContentActive);
            this.RefreshBackgroundClickDeselect();
        }

        /// <summary>
        /// A click that misses a menu control must not clear the highlight while a screen or overlay
        /// is open. An empty stack restores the default so a world click can still clear a HUD widget.
        /// </summary>
        private void RefreshBackgroundClickDeselect()
        {
            var module = ResolveUiInputModule();
            if (module == null)
            {
                return;
            }

            var menuOpen = this.activeScreen != null || this.overlayStack.Count > 0;
            module.deselectOnBackgroundClick = !menuOpen;
        }

        private static InputSystemUIInputModule ResolveUiInputModule()
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                eventSystem = UnityEngine.Object.FindFirstObjectByType<EventSystem>();
            }

            if (eventSystem == null)
            {
                return null;
            }

            return eventSystem.GetComponent<InputSystemUIInputModule>();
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

            if (this.clock != null)
            {
                if (shouldPause && this.pauseScope == null)
                {
                    this.pauseScope = this.clock.CreateScope(0f);
                    this.onUiPauseChanged?.Invoke(true);
                }
                else if (!shouldPause && this.pauseScope != null)
                {
                    this.pauseScope.Dispose();
                    this.pauseScope = null;
                    this.onUiPauseChanged?.Invoke(false);
                }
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
