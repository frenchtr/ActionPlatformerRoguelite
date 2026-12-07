using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.Style;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.UI.OnScreenControls
{
    /// <summary>
    /// Mirrors Player action values onto the on-screen stick and buttons so keyboard,
    /// mouse, gamepad, and touch input are all visible on the UGUI controls.
    /// </summary>
    public class OnScreenControlsVisualizer : MonoBehaviour
    {
        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private GameplayInputGate inputGate;

        [SerializeField]
        private CanvasGroup canvasGroup;

        [SerializeField]
        private RectTransform stick;

        [SerializeField]
        private Graphic stickGraphic;

        [SerializeField]
        private float movementRange = 50f;

        [SerializeField]
        private Graphic jumpGraphic;

        [SerializeField]
        private Graphic dashGraphic;

        [SerializeField]
        private Graphic attackGraphic;

        [SerializeField]
        private Color idleColor = WithAlpha(DialogChromePalette.InkDim, 0.55f);

        [SerializeField]
        private Color pressedColor = WithAlpha(DialogChromePalette.Ember, 0.92f);

        private InputAction move;

        private InputAction jump;

        private InputAction dash;

        private InputAction attack;

        private Vector2 stickOrigin;

        private static Color WithAlpha(Color color, float alpha)
        {
            return new Color(color.r, color.g, color.b, alpha);
        }

        private void Awake()
        {
            if (this.stick != null)
            {
                this.stickOrigin = this.stick.anchoredPosition;
            }

            if (this.canvasGroup == null)
            {
                this.canvasGroup = this.GetComponent<CanvasGroup>();
            }
        }

        private void OnEnable()
        {
            if (this.inputGate != null)
            {
                this.inputGate.LockChanged += this.OnLockChanged;
                this.ApplyLockVisual(this.inputGate.IsLocked);
            }

            if (this.actions == null)
            {
                return;
            }

            var map = this.actions.FindActionMap("Player", true);
            this.move = map.FindAction("Move", true);
            this.jump = map.FindAction("Jump", true);
            this.dash = map.FindAction("Dash", true);
            this.attack = map.FindAction("Attack", true);
            map.Enable();
        }

        private void OnDisable()
        {
            if (this.inputGate != null)
            {
                this.inputGate.LockChanged -= this.OnLockChanged;
            }

            this.move = null;
            this.jump = null;
            this.dash = null;
            this.attack = null;
        }

        private void LateUpdate()
        {
            if (this.inputGate != null && this.inputGate.IsLocked)
            {
                return;
            }

            this.UpdateStick();
            this.UpdateButton(this.jumpGraphic, this.jump);
            this.UpdateButton(this.dashGraphic, this.dash);
            this.UpdateButton(this.attackGraphic, this.attack);
        }

        private void OnLockChanged(bool locked)
        {
            this.ApplyLockVisual(locked);
        }

        private void ApplyLockVisual(bool locked)
        {
            if (this.canvasGroup == null)
            {
                return;
            }

            this.canvasGroup.alpha = locked ? 0f : 1f;
            this.canvasGroup.interactable = !locked;
            this.canvasGroup.blocksRaycasts = !locked;
        }

        private void UpdateStick()
        {
            if (this.stick == null)
            {
                return;
            }

            var value = this.move != null ? this.move.ReadValue<Vector2>() : Vector2.zero;
            value = Vector2.ClampMagnitude(value, 1f);
            this.stick.anchoredPosition = this.stickOrigin + (value * this.movementRange);

            if (this.stickGraphic != null)
            {
                this.stickGraphic.color = value.sqrMagnitude > 0.01f ? this.pressedColor : this.idleColor;
            }
        }

        private void UpdateButton(Graphic graphic, InputAction action)
        {
            if (graphic == null)
            {
                return;
            }

            var pressed = action != null && action.IsPressed();
            graphic.color = pressed ? this.pressedColor : this.idleColor;
        }
    }
}
