using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.HUD.FloatingText
{
    /// <summary>
    /// Screen-space damage, heal, and gold numbers. Projects the body crown through the camera
    /// onto the HUD overlay. Character origins sit at the feet. Gold uses the world point
    /// on <c>GoldDroppedSignal</c>, already lifted above the killing blow.
    /// </summary>
    public sealed class FloatingText : MonoBehaviour
    {
        [SerializeField]
        private FloatingTextView view;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private FloatingTextStyle damageStyle;

        [SerializeField]
        private FloatingTextStyle healStyle;

        [SerializeField]
        private FloatingTextStyle goldStyle;

        [SerializeField]
        private float headClearance = FloatingTextProjection.DefaultHeadClearance;

        private FloatingTextPresenter presenter;

        private void Awake()
        {
            if (this.view == null)
            {
                this.view = this.GetComponent<FloatingTextView>();
            }

            if (this.view == null)
            {
                Debug.LogError("[FloatingText] View is not assigned.", this);
                return;
            }

            if (this.signalBus == null)
            {
                Debug.LogError("[FloatingText] ScriptableSignalBus is not assigned.", this);
                return;
            }

            if (this.damageStyle == null || this.healStyle == null || this.goldStyle == null)
            {
                Debug.LogError("[FloatingText] Damage, heal, and gold styles are not assigned.", this);
                return;
            }

            this.presenter = new FloatingTextPresenter(
                this.view,
                this.signalBus,
                this.Project,
                this.damageStyle,
                this.healStyle,
                this.goldStyle,
                this.ProjectWorld);
            this.presenter.Initialize();
        }

        private void OnDestroy()
        {
            this.presenter?.Dispose();
        }

        private Vector2? Project(IHasHealth target)
        {
            if (target is not Component component)
            {
                return null;
            }

            var capsule = component.GetComponent<CapsuleCollider>();
            if (!FloatingTextProjection.TryHeadWorldPoint(component.transform, capsule, this.headClearance, out var world))
            {
                return null;
            }

            return this.ProjectWorld(world);
        }

        private Vector2? ProjectWorld(Vector3 world)
        {
            var camera = Camera.main;
            if (camera == null)
            {
                return null;
            }

            var viewport = camera.WorldToViewportPoint(world);
            if (!FloatingTextProjection.IsOnScreen(viewport))
            {
                return null;
            }

            var canvasSize = this.CanvasSize();
            var screenSize = new Vector2(Screen.width, Screen.height);
            if (canvasSize.x < 1f || canvasSize.y < 1f || screenSize.x <= 0f || screenSize.y <= 0f)
            {
                return null;
            }

            var screen = camera.WorldToScreenPoint(world);
            return FloatingTextProjection.ScreenToCanvasCenter(screen, screenSize, canvasSize);
        }

        private Vector2 CanvasSize()
        {
            var rect = this.transform as RectTransform;
            if (rect == null)
            {
                return Vector2.zero;
            }

            return rect.rect.size;
        }
    }
}
