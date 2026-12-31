using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.UI.Framework
{
    /// <summary>
    /// Scrolls the focused menu from <c>UI/Scroll</c> (gamepad right stick)
    /// and brings a newly selected row into view.
    /// Uses its own input-asset clone so enabling the action cannot disable the
    /// shared UI map that <c>InputSystemUIInputModule</c> uses for navigation.
    /// Mouse wheel stays on <c>UI/ScrollWheel</c>.
    /// </summary>
    public sealed class MenuScrollInput : MonoBehaviour
    {
        public const float DefaultPixelsPerSecond = 900f;

        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private float pixelsPerSecond = DefaultPixelsPerSecond;

        private InputActionAsset runtimeActions;
        private InputAction scrollAction;
        private GameObject previousSelection;

        private void OnEnable()
        {
            this.previousSelection = null;
            this.Bind();
        }

        private void OnDisable()
        {
            this.Unbind();
        }

        private void OnDestroy()
        {
            this.Unbind();
        }

        private void Update()
        {
            this.ApplyStick();

            var eventSystem = EventSystem.current;
            var selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            MenuScroll.FollowSelection(ref this.previousSelection, selected);
        }

        private void ApplyStick()
        {
            if (this.scrollAction == null)
            {
                return;
            }

            var stick = this.scrollAction.ReadValue<Vector2>();
            if (stick.sqrMagnitude <= 0f)
            {
                return;
            }

            var eventSystem = EventSystem.current;
            var selected = eventSystem != null ? eventSystem.currentSelectedGameObject : null;
            var scrollRect = MenuScroll.Resolve(selected);
            if (scrollRect == null)
            {
                return;
            }

            MenuScroll.Apply(scrollRect, stick, this.pixelsPerSecond, Time.unscaledDeltaTime);
        }

        private void Bind()
        {
            this.Unbind();

            if (this.actions == null)
            {
                Debug.LogWarning("[MenuScrollInput] Input actions are not assigned.", this);
                return;
            }

            this.runtimeActions = Instantiate(this.actions);
            this.runtimeActions.name = this.actions.name + " (Menu Scroll)";
            this.scrollAction = this.runtimeActions.FindAction("UI/Scroll", throwIfNotFound: false);
            if (this.scrollAction == null)
            {
                Debug.LogWarning("[MenuScrollInput] Missing UI/Scroll action.", this);
                this.Unbind();
                return;
            }

            this.scrollAction.Enable();
        }

        private void Unbind()
        {
            if (this.scrollAction != null)
            {
                this.scrollAction.Disable();
                this.scrollAction = null;
            }

            if (this.runtimeActions != null)
            {
                Destroy(this.runtimeActions);
                this.runtimeActions = null;
            }
        }
    }
}
