using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public class PlayerCharacterInput : CharacterCommandSource
    {
        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private GameplayInputGate inputGate;

        private InputAction move;

        private InputAction jump;

        private InputAction dash;

        private InputAction attack;

        private InputAction ability;

        private InputAction block;

        private bool jumpDown;

        private bool dashDown;

        private bool attackDown;

        private bool abilityDown;

        private bool blockDown;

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
            this.attack = map.FindAction("Attack", true);
            this.ability = map.FindAction("Ability", true);
            this.block = map.FindAction("Block", true);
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
            if (this.IsInputLocked())
            {
                this.jumpDown = false;
                this.dashDown = false;
                this.attackDown = false;
                this.abilityDown = false;
                this.blockDown = false;
                return;
            }

            if (this.jump != null && this.jump.WasPressedThisFrame())
            {
                this.jumpDown = true;
            }

            if (this.dash != null && this.dash.WasPressedThisFrame())
            {
                this.dashDown = true;
            }

            if (this.attack != null && this.attack.WasPressedThisFrame())
            {
                this.attackDown = true;
            }

            if (this.ability != null && this.ability.WasPressedThisFrame())
            {
                this.abilityDown = true;
            }

            if (this.block != null && this.block.WasPressedThisFrame())
            {
                this.blockDown = true;
            }
        }

        public override CharacterCommand Consume()
        {
            if (this.IsInputLocked())
            {
                this.jumpDown = false;
                this.dashDown = false;
                this.attackDown = false;
                this.abilityDown = false;
                this.blockDown = false;
                this.Current = default;
                return default;
            }

            var command = new CharacterCommand
            {
                MoveX = this.move != null ? this.move.ReadValue<Vector2>().x : 0f,
                JumpDown = this.jumpDown,
                JumpHeld = this.jump != null && this.jump.IsPressed(),
                DashDown = this.dashDown,
                AttackDown = this.attackDown,
                AbilityDown = this.abilityDown,
                AbilityHeld = this.ability != null && this.ability.IsPressed(),
                BlockDown = this.blockDown,
                BlockHeld = this.block != null && this.block.IsPressed(),
            };

            this.jumpDown = false;
            this.dashDown = false;
            this.attackDown = false;
            this.abilityDown = false;
            this.blockDown = false;
            this.Current = command;
            return command;
        }

        private bool IsInputLocked()
        {
            return this.inputGate != null && this.inputGate.IsLocked;
        }
    }
}
