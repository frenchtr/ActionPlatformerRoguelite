using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.ActiveBoons;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Tooltips;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Abilities.AbilityCooldown
{
    /// <summary>
    /// Mouse hover Tooltip for the Ability HUD indicator.
    /// </summary>
    public sealed class AbilityCooldownInteraction : MonoBehaviour
    {
        private SignatureAbilityCatalog catalog;
        private AbilityCasterModule entity;
        private AbilityCooldownIndicatorView view;
        private bool hovering;

        public void Bind(
            SignatureAbilityCatalog catalog,
            AbilityCasterModule entity,
            AbilityCooldownIndicatorView view)
        {
            this.catalog = catalog;
            this.entity = entity;
            this.view = view;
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

            var rect = (RectTransform)this.transform;
            var canvas = this.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera
                : null;
            var hit = RectTransformUtility.RectangleContainsScreenPoint(
                rect,
                mouse.position.ReadValue(),
                camera);
            if (!hit)
            {
                this.ClearHover();
                return;
            }

            this.hovering = true;
            this.ShowTooltip(rect);
        }

        private void ShowTooltip(RectTransform rect)
        {
            if (!this.TryContent(out var content))
            {
                this.HideTooltip();
                return;
            }

            var host = TooltipHost.Ensure();
            host?.Show(this, content, rect);
        }

        private bool TryContent(out TooltipContent content)
        {
            content = default;
            if (this.catalog == null || this.entity is not IHasEquippedAbility equipped)
            {
                return false;
            }

            if (!this.catalog.TryGet(equipped.EquippedAbilityId, out var entry) || entry == null)
            {
                return false;
            }

            var stage = this.entity is IHasAbilityStage staged ? staged.AbilityStage : 1;
            var icon = this.view != null && this.view.CurrentIcon != null
                ? this.view.CurrentIcon
                : entry.IconForStage(stage);
            content = TooltipContent.Simple(icon, entry.DisplayName, entry.Description);
            return !content.IsEmpty;
        }

        private void HideTooltip()
        {
            TooltipHost.Current?.Hide(this);
        }

        private void ClearHover()
        {
            if (!this.hovering)
            {
                return;
            }

            this.hovering = false;
            this.HideTooltip();
        }
    }
}
