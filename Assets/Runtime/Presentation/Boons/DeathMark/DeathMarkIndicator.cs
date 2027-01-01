using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.OverheadHealthBar;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Boons.DeathMark
{
    /// <summary>
    /// Screen-space targeting mark that follows the enemy Marked for Death currently hunts.
    /// </summary>
    [DefaultExecutionOrder(110)]
    public sealed class DeathMarkIndicator : MonoBehaviour
    {
        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private RectTransform mark;

        [SerializeField]
        private CanvasGroup canvasGroup;

        [SerializeField]
        private float screenOffsetY = 36f;

        private RectTransform rect;

        private void Awake()
        {
            this.rect = (RectTransform)this.transform;
            this.SetVisible(false);
        }

        private void LateUpdate()
        {
            var target = this.FindMarkedHealth();
            if (target == null || this.mark == null || this.rect == null)
            {
                this.SetVisible(false);
                return;
            }

            var world = OverheadHealthBarRules.HeadWorldPosition(target.transform);
            var camera = Camera.main;
            if (!OverheadHealthBarRules.TryScreenPoint(camera, world, out var screen)
                || !OverheadHealthBarRules.IsOnScreen(screen, Screen.width, Screen.height))
            {
                this.SetVisible(false);
                return;
            }

            screen.y += this.screenOffsetY;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(this.rect, screen, null, out var local))
            {
                this.SetVisible(false);
                return;
            }

            this.mark.anchoredPosition = local;
            this.SetVisible(true);
        }

        private HealthBehaviour FindMarkedHealth()
        {
            var root = this.playerService != null ? this.playerService.Player?.Root : null;
            if (root == null)
            {
                return null;
            }

            var rules = root.GetComponent<BoonRulesBehaviour>()
                ?? root.GetComponentInChildren<BoonRulesBehaviour>(true);
            var marked = rules != null ? rules.DeathMark : null;
            if (marked is not Component component || component == null)
            {
                return null;
            }

            var health = component.GetComponent<HealthBehaviour>()
                ?? component.GetComponentInParent<HealthBehaviour>();
            if (health == null || health.Health == null || health.Health.IsDead)
            {
                return null;
            }

            return health;
        }

        private void SetVisible(bool visible)
        {
            if (this.canvasGroup == null)
            {
                this.canvasGroup = this.GetComponent<CanvasGroup>();
            }

            if (this.canvasGroup == null)
            {
                return;
            }

            this.canvasGroup.alpha = visible ? 1f : 0f;
            this.canvasGroup.blocksRaycasts = false;
            this.canvasGroup.interactable = false;
        }
    }
}
