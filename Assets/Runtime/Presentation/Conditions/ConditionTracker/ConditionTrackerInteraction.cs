using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker
{
    /// <summary>
    /// Mouse hover Tooltips for Condition icons. Uses screen-space hits so overlay dimmers
    /// and overhead bars that ignore raycasts still reveal copy.
    /// </summary>
    public sealed class ConditionTrackerInteraction : MonoBehaviour
    {
        private ConditionTrackerView view;
        private CanvasGroup canvasGroup;
        private int hoverIndex = -1;

        private void Awake()
        {
            this.view = this.GetComponent<ConditionTrackerView>();
            this.canvasGroup = this.GetComponentInParent<CanvasGroup>();
        }

        private void OnDisable()
        {
            this.ClearHover();
        }

        private void OnDestroy()
        {
            this.ClearHover();
        }

        private void Update()
        {
            if (this.view == null || ActiveBoonsInspectSession.IsOpen)
            {
                return;
            }

            if (this.canvasGroup != null && this.canvasGroup.alpha <= 0.01f)
            {
                this.ClearHover();
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null)
            {
                this.ClearHover();
                return;
            }

            var hit = this.HitIndex(mouse.position.ReadValue());
            if (hit == this.hoverIndex)
            {
                if (hit >= 0)
                {
                    this.ShowTooltip(hit);
                }

                return;
            }

            this.hoverIndex = hit;
            if (hit < 0)
            {
                this.HideTooltip();
                return;
            }

            this.ShowTooltip(hit);
        }

        private int HitIndex(Vector2 screen)
        {
            var canvas = this.view.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;
            for (var i = 0; i < this.view.VisibleCount; i++)
            {
                if (!this.view.TryGetIcon(i, out var rect, out _) || rect == null)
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
            if (!this.view.TryGetIcon(index, out var rect, out var state))
            {
                this.HideTooltip();
                return;
            }

            var host = TooltipHost.Ensure();
            host?.Show(this, state.ToTooltip(), rect);
        }

        private void HideTooltip()
        {
            TooltipHost.Current?.Hide(this);
        }

        private void ClearHover()
        {
            if (this.hoverIndex < 0)
            {
                this.HideTooltip();
                return;
            }

            this.hoverIndex = -1;
            this.HideTooltip();
        }
    }
}
