using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Offerings.PendingOfferingBadge;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons
{
    /// <summary>
    /// Mouse hover and gamepad inspect for Active Boons. Clicks stay inert so Attack is not stolen.
    /// </summary>
    public sealed class ActiveBoonsInteraction : MonoBehaviour
    {
        private const float NavigateThreshold = 0.55f;
        private const float NavigateRepeat = 0.18f;
        private const string InspectLockReason = "boon-inspect";

        private ActiveBoonsView view;
        private InputActionAsset runtimeActions;
        private InputAction inspectAction;
        private InputAction cancelAction;
        private InputAction navigateAction;
        private ITimeScope pauseScope;
        private GameplayInputGate inputGate;
        private ScriptableTimeService timeService;
        private UIService uiService;
        private int focusedIndex = -1;
        private int hoverIndex = -1;
        private float nextNavigateTime;
        private string promptGroup;
        private bool inspectOpen;

        private void Awake()
        {
            this.view = this.GetComponent<ActiveBoonsView>();
        }

        private void OnEnable()
        {
            this.BindActions();
        }

        private void OnDisable()
        {
            this.CloseInspect();
            this.HideTooltip();
            this.UnbindActions();
        }

        private void OnDestroy()
        {
            this.CloseInspect();
            this.UnbindActions();
        }

        private void Update()
        {
            if (this.view == null)
            {
                return;
            }

            this.RefreshPrompt();
            if (this.inspectOpen)
            {
                this.UpdateInspect();
                return;
            }

            this.UpdateHover();
            this.TryOpenInspect();
        }

        private void UpdateHover()
        {
            if (ActiveBoonsInspectSession.IsOpen)
            {
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null)
            {
                this.ClearHover();
                return;
            }

            var screen = mouse.position.ReadValue();
            var hit = this.HitIndex(screen);
            if (hit == this.hoverIndex)
            {
                if (hit >= 0)
                {
                    this.ShowTooltip(hit);
                }

                return;
            }

            this.hoverIndex = hit;
            this.view.SetHighlighted(hit);
            if (hit < 0)
            {
                this.HideTooltip();
                return;
            }

            this.ShowTooltip(hit);
        }

        private void TryOpenInspect()
        {
            if (this.inspectAction == null || !this.inspectAction.WasPressedThisFrame())
            {
                return;
            }

            if (!this.CanOpenInspect())
            {
                return;
            }

            this.OpenInspect();
        }

        private bool CanOpenInspect()
        {
            if (this.view.VisibleCount <= 0)
            {
                return false;
            }

            this.ResolveServices();
            if (this.uiService != null && this.uiService.IsBound)
            {
                if (this.uiService.OverlayCount > 0 || this.uiService.ActiveScreen != null)
                {
                    return false;
                }
            }

            if (this.inputGate != null && this.inputGate.IsLocked)
            {
                return false;
            }

            return true;
        }

        private void OpenInspect()
        {
            this.ResolveServices();
            this.inspectOpen = true;
            this.hoverIndex = -1;
            this.focusedIndex = 0;
            this.nextNavigateTime = 0f;
            ActiveBoonsInspectSession.Open(this.CloseInspect);
            this.inputGate?.PushLock(InspectLockReason);
            if (this.timeService != null && this.timeService.Gameplay != null)
            {
                this.pauseScope = this.timeService.Gameplay.CreateScope(0f);
            }

            this.view.SetHighlighted(this.focusedIndex);
            this.ShowTooltip(this.focusedIndex);
            this.view.SetInspectPrompt(string.Empty);
        }

        private void CloseInspect()
        {
            if (!this.inspectOpen)
            {
                return;
            }

            this.inspectOpen = false;
            this.focusedIndex = -1;
            ActiveBoonsInspectSession.Close();
            this.inputGate?.PopLock(InspectLockReason);
            if (this.pauseScope != null)
            {
                this.pauseScope.Dispose();
                this.pauseScope = null;
            }

            this.view?.SetHighlighted(-1);
            this.HideTooltip();
        }

        private void UpdateInspect()
        {
            if (this.inspectAction != null && this.inspectAction.WasPressedThisFrame())
            {
                this.CloseInspect();
                return;
            }

            if (this.cancelAction != null && this.cancelAction.WasPressedThisFrame())
            {
                this.CloseInspect();
                return;
            }

            if (this.view.VisibleCount <= 0)
            {
                this.CloseInspect();
                return;
            }

            if (this.focusedIndex >= this.view.VisibleCount)
            {
                this.focusedIndex = this.view.VisibleCount - 1;
            }

            this.UpdateNavigate();
            this.view.SetHighlighted(this.focusedIndex);
            this.ShowTooltip(this.focusedIndex);
        }

        private void UpdateNavigate()
        {
            if (this.navigateAction == null)
            {
                return;
            }

            var value = this.navigateAction.ReadValue<Vector2>();
            var dx = value.x > NavigateThreshold ? 1 : value.x < -NavigateThreshold ? -1 : 0;
            var dy = value.y > NavigateThreshold ? 1 : value.y < -NavigateThreshold ? -1 : 0;
            if (dx == 0 && dy == 0)
            {
                this.nextNavigateTime = 0f;
                return;
            }

            if (Time.unscaledTime < this.nextNavigateTime)
            {
                return;
            }

            this.focusedIndex = ActiveBoonsInspectNavigation.Move(
                this.focusedIndex,
                this.view.VisibleCount,
                this.view.SlotsPerRow,
                dx,
                dy);
            this.nextNavigateTime = Time.unscaledTime + NavigateRepeat;
        }

        private int HitIndex(Vector2 screen)
        {
            var canvas = this.view.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;
            for (var i = 0; i < this.view.VisibleCount; i++)
            {
                if (!this.view.TryGetSlotRect(i, out var rect) || rect == null)
                {
                    continue;
                }

                if (RectTransformUtility.RectangleContainsScreenPoint(rect, screen, camera))
                {
                    return i;
                }
            }

            return -1;
        }

        private void ShowTooltip(int index)
        {
            if (!this.view.TryGetSlotState(index, out var state) || !this.view.TryGetSlotRect(index, out var rect))
            {
                this.HideTooltip();
                return;
            }

            var host = TooltipHost.Ensure();
            host?.Show(this, state.ToTooltip(), (RectTransform)this.view.transform);
        }

        private void HideTooltip()
        {
            TooltipHost.Current?.Hide(this);
        }

        private void ClearHover()
        {
            if (this.hoverIndex < 0)
            {
                return;
            }

            this.hoverIndex = -1;
            this.view.SetHighlighted(-1);
            this.HideTooltip();
        }

        private void RefreshPrompt()
        {
            var group = InputBindingPrompt.NextGroup(
                this.promptGroup,
                Gamepad.current,
                Keyboard.current,
                Mouse.current);
            this.promptGroup = group;
            var show = !this.inspectOpen
                && this.view.VisibleCount > 0
                && group == InputBindingPrompt.GamepadGroup
                && this.CanShowPrompt();
            if (!show)
            {
                this.view.SetInspectPrompt(string.Empty);
                return;
            }

            var action = this.runtimeActions != null
                ? this.runtimeActions.FindAction("Player/Inspect", throwIfNotFound: false)
                : this.inspectAction;
            this.view.SetInspectPrompt(InputBindingPrompt.Format(action, group));
        }

        private bool CanShowPrompt()
        {
            this.ResolveServices();
            if (this.uiService != null && this.uiService.IsBound)
            {
                return this.uiService.OverlayCount <= 0 && this.uiService.ActiveScreen == null;
            }

            return true;
        }

        private void BindActions()
        {
            this.UnbindActions();
            var asset = FindActions();
            if (asset == null)
            {
                return;
            }

            this.runtimeActions = Instantiate(asset);
            this.runtimeActions.name = asset.name + " (ActiveBoons Inspect)";
            var player = this.runtimeActions.FindActionMap("Player", throwIfNotFound: false);
            this.inspectAction = player?.FindAction("Inspect", throwIfNotFound: false);
            this.inspectAction?.Enable();
            var ui = this.runtimeActions.FindActionMap("UI", throwIfNotFound: false);
            this.cancelAction = ui?.FindAction("Cancel", throwIfNotFound: false);
            this.navigateAction = ui?.FindAction("Navigate", throwIfNotFound: false);
            this.cancelAction?.Enable();
            this.navigateAction?.Enable();
        }

        private void UnbindActions()
        {
            this.inspectAction?.Disable();
            this.cancelAction?.Disable();
            this.navigateAction?.Disable();
            this.inspectAction = null;
            this.cancelAction = null;
            this.navigateAction = null;
            if (this.runtimeActions != null)
            {
                if (UnityEngine.Application.isPlaying)
                {
                    Destroy(this.runtimeActions);
                }
                else
                {
                    DestroyImmediate(this.runtimeActions);
                }

                this.runtimeActions = null;
            }
        }

        private void ResolveServices()
        {
            if (this.uiService == null)
            {
                var services = Resources.FindObjectsOfTypeAll<UIService>();
                for (var i = 0; i < services.Length; i++)
                {
                    if (services[i] != null && services[i].IsBound)
                    {
                        this.uiService = services[i];
                        break;
                    }
                }
            }

            if (this.inputGate == null)
            {
                var gates = Resources.FindObjectsOfTypeAll<GameplayInputGate>();
                if (gates.Length > 0)
                {
                    this.inputGate = gates[0];
                }
            }

            if (this.timeService == null)
            {
                var times = Resources.FindObjectsOfTypeAll<ScriptableTimeService>();
                if (times.Length > 0)
                {
                    this.timeService = times[0];
                }
            }
        }

        private static InputActionAsset FindActions()
        {
            var eventSystem = UnityEngine.EventSystems.EventSystem.current;
            var module = eventSystem != null ? eventSystem.GetComponent<InputSystemUIInputModule>() : null;
            if (module != null && module.actionsAsset != null)
            {
                return module.actionsAsset;
            }

            var assets = Resources.FindObjectsOfTypeAll<InputActionAsset>();
            for (var i = 0; i < assets.Length; i++)
            {
                if (assets[i] != null && assets[i].name == "InputSystem_Actions")
                {
                    return assets[i];
                }
            }

            return assets.Length > 0 ? assets[0] : null;
        }
    }
}
