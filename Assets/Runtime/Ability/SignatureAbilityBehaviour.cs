using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    public class SignatureAbilityBehaviour : MonoBehaviour, IHasAbilityCooldown
    {
        [Header("Cooldown")]
        [SerializeField]
        private float cooldownDuration = 4f;

        [Header("Dependencies")]
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private InputActionAsset actions;

        private SignatureAbility ability;
        private InputAction abilityAction;

        public SignatureAbility Ability => this.ability;

        public IAbilityCooldown AbilityCooldown => this.ability;

        private void Awake()
        {
            this.ability = new SignatureAbility(this, this.signalBus, this.cooldownDuration);
        }

        private void OnEnable()
        {
            if (this.actions == null)
            {
                return;
            }

            var map = this.actions.FindActionMap("Player", true);
            this.abilityAction = map.FindAction("Ability", true);
            this.abilityAction.Enable();
        }

        private void OnDisable()
        {
            this.abilityAction?.Disable();
            this.abilityAction = null;
        }

        private void Update()
        {
            if (this.abilityAction != null && this.abilityAction.WasPressedThisFrame())
            {
                this.ability?.TryCast();
            }

            this.ability?.Tick(Time.deltaTime);
        }

        [ContextMenu("Force Cast")]
        private void ForceCast()
        {
            this.ability?.TryCast();
        }

        [ContextMenu("Reset Cooldown")]
        private void ResetCooldown()
        {
            this.ability?.Reset();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            this.cooldownDuration = Mathf.Max(0f, this.cooldownDuration);
            this.ability?.SetDuration(this.cooldownDuration);
        }
#endif
    }
}
