using System.Collections.Generic;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Abilities
{
    public sealed class AbilityCasterBehaviour : MonoBehaviour
    {
        [SerializeField]
        private AbilityDefinition[] loadout;

        [SerializeField]
        private HealthBehaviour health;

        [SerializeField]
        private CharacterMovementController movement;

        [SerializeField]
        private KinematicCharacterMotor motor;

        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private FireballProjectile fireballPrefab;

        [SerializeField]
        private Transform castOrigin;

        private AbilityCaster caster;
        private IAbilityWorld world;
        private readonly InputAction[] abilityActions = new InputAction[4];

        public AbilityCaster Caster => this.caster;

        private void Awake()
        {
            if (this.health == null)
            {
                this.health = this.GetComponent<HealthBehaviour>();
            }

            if (this.movement == null)
            {
                this.movement = this.GetComponent<CharacterMovementController>();
            }

            if (this.motor == null)
            {
                this.motor = this.GetComponent<KinematicCharacterMotor>();
            }

            var abilities = new List<IAbility>();
            if (this.loadout != null)
            {
                for (var i = 0; i < this.loadout.Length; i++)
                {
                    if (this.loadout[i] != null)
                    {
                        abilities.Add(this.loadout[i]);
                    }
                }
            }

            this.caster = new AbilityCaster(abilities);
            this.world = new PhysicsAbilityWorld(this.transform, this.motor, this.hitMask, this.fireballPrefab);
        }

        private void OnEnable()
        {
            if (this.actions == null)
            {
                return;
            }

            var map = this.actions.FindActionMap("Player", false);
            if (map == null)
            {
                return;
            }

            this.abilityActions[0] = map.FindAction("Ability1", false) ?? map.FindAction("Attack", false);
            this.abilityActions[1] = map.FindAction("Ability2", false);
            this.abilityActions[2] = map.FindAction("Ability3", false);
            this.abilityActions[3] = map.FindAction("Ability4", false);
            map.Enable();
        }

        private void OnDisable()
        {
            for (var i = 0; i < this.abilityActions.Length; i++)
            {
                this.abilityActions[i] = null;
            }
        }

        private void Update()
        {
            this.caster?.Tick(Time.deltaTime);

            if (this.caster == null)
            {
                return;
            }

            for (var i = 0; i < this.abilityActions.Length; i++)
            {
                var action = this.abilityActions[i];
                if (action != null && action.WasPressedThisFrame())
                {
                    this.TryCastSlot(i);
                }
            }
        }

        public AbilityCastResult TryCastSlot(int slotIndex)
        {
            if (this.caster == null || this.world == null)
            {
                return AbilityCastResult.InvalidContext;
            }

            if (slotIndex < 0 || slotIndex >= this.caster.SlotCount)
            {
                return AbilityCastResult.InvalidContext;
            }

            var facing = this.movement != null ? this.movement.FacingSign : 1;
            var origin = this.castOrigin != null ? this.castOrigin.position : this.transform.position;
            var context = new AbilityCastContext
            {
                Origin = origin,
                Direction = new Vector3(facing, 0f, 0f),
                SelfHealth = this.health,
                World = this.world,
                Caster = this,
            };

            var result = this.caster.TryCast(slotIndex, in context);
            Debug.Log($"[Abilities] Slot {slotIndex} ({this.caster.GetSlot(slotIndex).Ability.Id}) => {result}");
            return result;
        }
    }
}
