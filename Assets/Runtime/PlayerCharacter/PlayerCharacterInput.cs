using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class PlayerCharacterInput : CharacterCommandSource
    {
        [SerializeField]
        private InputActionAsset actions;

        private InputAction move;

        private InputAction jump;

        private InputAction dash;

        private bool jumpDown;

        private bool dashDown;

        public CharacterCommand Current { get; private set; }

        private void OnEnable()
        {
            if (this.actions == null)
            {
                return;
            }

            var map = this.actions.FindActionMap("Player", true);
            this.move = map.FindAction("Move", true);
            this.jump = map.FindAction("Jump", true);
            this.dash = map.FindAction("Dash", true);
            map.Enable();
        }

        private void OnDisable()
        {
            if (this.actions == null)
            {
                return;
            }

            this.actions.FindActionMap("Player", false)?.Disable();
        }

        private void Update()
        {
            if (this.jump != null && this.jump.WasPressedThisFrame())
            {
                this.jumpDown = true;
            }

            if (this.dash != null && this.dash.WasPressedThisFrame())
            {
                this.dashDown = true;
            }
        }

        public override CharacterCommand Consume()
        {
            var command = new CharacterCommand
            {
                MoveX = this.move != null ? this.move.ReadValue<Vector2>().x : 0f,
                JumpDown = this.jumpDown,
                JumpHeld = this.jump != null && this.jump.IsPressed(),
                DashDown = this.dashDown,
            };

            this.jumpDown = false;
            this.dashDown = false;
            this.Current = command;
            return command;
        }
    }
}
