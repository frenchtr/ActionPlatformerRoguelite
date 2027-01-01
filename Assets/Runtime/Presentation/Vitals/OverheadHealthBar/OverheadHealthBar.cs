using TravisRFrench.ActionPlatformerRoguelite.Domain.Conditions;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Conditions.ConditionTracker;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.HealthBar;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Vitals.OverheadHealthBar
{
    /// <summary>
    /// One overhead Health bar and the Condition icons under it, bound to a single Health entity.
    /// </summary>
    public class OverheadHealthBar : MonoBehaviour
    {
        [SerializeField]
        private HealthBarView healthView;

        [SerializeField]
        private ConditionTrackerView conditionView;

        [SerializeField]
        private CanvasGroup canvasGroup;

        [SerializeField]
        private float screenOffsetY = 8f;

        private HealthBehaviour entity;
        private HealthBarPresenter healthPresenter;
        private ConditionTrackerPresenter conditionPresenter;
        private RectTransform rect;

        public HealthBehaviour Entity => this.entity;

        public void Bind(HealthBehaviour health, ScriptableSignalBus signalBus)
        {
            this.DisposePresenters();
            this.entity = health;
            this.rect = (RectTransform)this.transform;

            if (this.healthView == null || health == null || health.Health == null || signalBus == null)
            {
                Debug.LogError("[OverheadHealthBar] Missing view, Health, or signal bus.", this);
                return;
            }

            this.healthPresenter = new HealthBarPresenter(this.healthView, signalBus, health);
            this.healthPresenter.Initialize();
            this.healthView.SetTo(((IHealth)health.Health).GetPercentage());

            if (this.conditionView != null)
            {
                var bank = EnsureBank(health, signalBus);
                this.conditionPresenter = new ConditionTrackerPresenter(this.conditionView, signalBus, bank);
                this.conditionPresenter.Initialize();
            }
        }

        public void Follow(Camera camera, RectTransform canvas, float screenOffset)
        {
            if (this.entity == null || this.rect == null || canvas == null)
            {
                this.SetVisible(false);
                return;
            }

            var world = OverheadHealthBarRules.HeadWorldPosition(this.entity.transform);
            if (!OverheadHealthBarRules.TryScreenPoint(camera, world, out var screen)
                || !OverheadHealthBarRules.IsOnScreen(screen, Screen.width, Screen.height))
            {
                this.SetVisible(false);
                return;
            }

            screen.y += screenOffset > 0f ? screenOffset : this.screenOffsetY;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out var local))
            {
                this.SetVisible(false);
                return;
            }

            this.rect.anchoredPosition = local;
            this.SetVisible(true);
        }

        public void DisposePresenters()
        {
            this.healthPresenter?.Dispose();
            this.healthPresenter = null;
            this.conditionPresenter?.Dispose();
            this.conditionPresenter = null;
        }

        private void OnDestroy()
        {
            this.DisposePresenters();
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

        private static ConditionBank EnsureBank(HealthBehaviour health, ScriptableSignalBus signalBus)
        {
            var bank = health.GetComponent<ConditionBank>()
                ?? health.GetComponentInChildren<ConditionBank>(true);
            if (bank == null)
            {
                bank = health.gameObject.AddComponent<ConditionBank>();
            }

            bank.AssignSignalBus(signalBus);
            return bank;
        }
    }
}
