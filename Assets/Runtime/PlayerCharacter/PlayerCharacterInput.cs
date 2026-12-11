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

        private InputActionAsset runtimeActions;

        private InputAction move;

        private InputAction verticalAim;

        private InputAction jump;

        private InputAction dash;

        private InputAction backstep;

        private InputAction attack;

        private InputAction ability;

        private InputAction block;

        private InputAction interact;

        private InputActionMap playerMap;

        private bool jumpDown;

        private bool dashDown;

        private bool backstepDown;

        private bool attackDown;

        private bool attackWasHeld;

        private bool attackHoldCancelled;

        private bool abilityDown;

        private bool blockDown;

        private bool interactDown;

        public CharacterCommand Current { get; private set; }

        private void OnEnable()
        {
            this.BindActions();
            if (this.inputGate != null)
            {
                this.inputGate.LockChanged += this.OnInputLockChanged;
                this.ApplyPlayerMapEnabled(!this.IsInputLocked());
            }
        }

        private void OnDisable()
        {
            if (this.inputGate != null)
            {
                this.inputGate.LockChanged -= this.OnInputLockChanged;
            }

            this.UnbindActions();
        }

        private void OnDestroy()
        {
            if (this.inputGate != null)
            {
                this.inputGate.LockChanged -= this.OnInputLockChanged;
            }

            this.UnbindActions();
        }

        private void Update()
        {
            this.inputGate?.Tick();

            if (this.IsInputLocked())
            {
                this.attackHoldCancelled = true;
                this.jumpDown = false;
                this.dashDown = false;
                this.backstepDown = false;
                this.attackDown = false;
                this.attackWasHeld = false;
                this.abilityDown = false;
                this.blockDown = false;
                this.interactDown = false;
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

            if (this.backstep != null && this.backstep.WasPressedThisFrame())
            {
                this.backstepDown = true;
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

            if (this.interact != null && this.interact.WasPressedThisFrame())
            {
                this.interactDown = true;
            }
        }

        protected override CharacterCommand OnConsume()
        {
            if (this.IsInputLocked())
            {
                this.attackHoldCancelled = true;
                this.jumpDown = false;
                this.dashDown = false;
                this.backstepDown = false;
                this.attackDown = false;
                this.attackWasHeld = false;
                this.abilityDown = false;
                this.blockDown = false;
                this.interactDown = false;
                var locked = new CharacterCommand { AttackCancelled = true };
                this.Current = locked;
                return locked;
            }

            var pressed = this.attack != null && this.attack.IsPressed();
            var attackCancelled = this.attackHoldCancelled;
            var attackHeld = pressed && !attackCancelled;
            if (attackCancelled && !pressed)
            {
                this.attackHoldCancelled = false;
            }

            var attackReleased = this.attackWasHeld && !attackHeld && !attackCancelled;
            this.attackWasHeld = attackHeld;

            var command = new CharacterCommand
            {
                MoveX = this.move != null ? this.move.ReadValue<Vector2>().x : 0f,
                AimY = this.ReadAimY(),
                JumpDown = this.jumpDown,
                JumpHeld = this.jump != null && this.jump.IsPressed(),
                AdvanceDown = this.dashDown,
                BackstepDown = this.backstepDown,
                AttackDown = this.attackDown,
                AttackHeld = attackHeld,
                AttackReleased = attackReleased,
                AttackCancelled = attackCancelled,
                AbilityDown = this.abilityDown,
                AbilityHeld = this.ability != null && this.ability.IsPressed(),
                BlockDown = this.blockDown,
                BlockHeld = this.block != null && this.block.IsPressed(),
                InteractDown = this.interactDown,
            };

            this.jumpDown = false;
            this.dashDown = false;
            this.backstepDown = false;
            this.attackDown = false;
            this.abilityDown = false;
            this.blockDown = false;
            this.interactDown = false;
            this.Current = command;
            return command;
        }

        private void BindActions()
        {
            this.UnbindActions();

            if (this.actions == null)
            {
                return;
            }

            // Runtime clone so enabling/disabling Player map does not mutate the shared
            // project asset used by OnScreenControls / DebugConsole / shop Interact, and so
            // a reimported .inputactions cannot leave a live InputActionState with stale indices.
            this.runtimeActions = Instantiate(this.actions);
            this.runtimeActions.name = this.actions.name + " (Player Runtime)";

            var map = this.runtimeActions.FindActionMap("Player", throwIfNotFound: false);
            if (map == null)
            {
                Debug.LogError("[PlayerCharacterInput] Missing Player action map on input asset.", this);
                this.UnbindActions();
                return;
            }

            this.playerMap = map;
            this.move = map.FindAction("Move", throwIfNotFound: false);
            this.verticalAim = map.FindAction("VerticalAim", throwIfNotFound: false);
            this.jump = map.FindAction("Jump", throwIfNotFound: false);
            this.dash = map.FindAction("Advance", throwIfNotFound: false)
                ?? map.FindAction("Dash", throwIfNotFound: false);
            this.backstep = map.FindAction("Backstep", throwIfNotFound: false);
            this.attack = map.FindAction("Attack", throwIfNotFound: false);
            this.ability = map.FindAction("Ability", throwIfNotFound: false);
            this.block = map.FindAction("Block", throwIfNotFound: false);
            this.interact = map.FindAction("Interact", throwIfNotFound: false);

            if (this.backstep == null)
            {
                Debug.LogWarning("[PlayerCharacterInput] Missing Backstep action; retreat will not arm.", this);
            }

            if (this.block == null)
            {
                Debug.LogWarning("[PlayerCharacterInput] Missing Block action; hold-block will not arm.", this);
            }

            if (this.verticalAim == null)
            {
                Debug.LogWarning("[PlayerCharacterInput] Missing VerticalAim action; aim tilt will be zero.", this);
            }

            this.ApplyPlayerMapEnabled(!this.IsInputLocked());
        }

        private void UnbindActions()
        {
            if (this.runtimeActions != null)
            {
                this.playerMap?.Disable();
                Destroy(this.runtimeActions);
                this.runtimeActions = null;
            }

            this.playerMap = null;
            this.move = null;
            this.verticalAim = null;
            this.jump = null;
            this.dash = null;
            this.backstep = null;
            this.attack = null;
            this.ability = null;
            this.block = null;
            this.interact = null;
        }

        private float ReadAimY()
        {
            if (this.verticalAim != null)
            {
                return this.verticalAim.ReadValue<float>();
            }

            // Fallback if VerticalAim is missing: left-stick Y still arrives on Move.
            return this.move != null ? this.move.ReadValue<Vector2>().y : 0f;
        }

        private void OnInputLockChanged(bool locked)
        {
            this.ApplyPlayerMapEnabled(!locked);
            if (locked)
            {
                this.attackHoldCancelled = true;
                this.jumpDown = false;
                this.dashDown = false;
                this.backstepDown = false;
                this.attackDown = false;
                this.attackWasHeld = false;
                this.abilityDown = false;
                this.blockDown = false;
                this.interactDown = false;
            }
        }

        private void ApplyPlayerMapEnabled(bool enabled)
        {
            if (this.playerMap == null)
            {
                return;
            }

            if (enabled)
            {
                this.playerMap.Enable();
            }
            else
            {
                this.playerMap.Disable();
            }
        }

        private bool IsInputLocked()
        {
            return this.inputGate != null && this.inputGate.IsLocked;
        }
    }
}
