using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability
{
    /// <summary>
    /// Hotkeyed signature ability: Q / left shoulder casts a self-centered AoE pulse on cooldown.
    /// </summary>
    public class SignatureAbilityBehaviour : MonoBehaviour, IHasAbilityCooldown, IAbilityLoadout, IDamageSource
    {
        private static readonly Collider[] HitBuffer = new Collider[32];

        [Header("Cooldown")]
        [SerializeField]
        private float cooldownDuration = 3f;

        [Header("Pulse")]
        [SerializeField]
        private float damage = 40f;

        [SerializeField]
        private float radius = 2.5f;

        [SerializeField]
        private float heightOffset = 1f;

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private bool drawPulseGizmo = true;

        [Header("Feedback")]
        [SerializeField]
        private Color pulseColor = new(0.35f, 0.85f, 1f, 0.55f);

        [SerializeField]
        private float pulseFeedbackDuration = 0.35f;

        [Header("Dependencies")]
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private InputActionAsset actions;

        [SerializeField]
        private GameplayInputGate inputGate;

        private SignatureAbility ability;
        private InputAction abilityAction;
        private bool isEvolved;
        private IHasHealth selfHealth;

        public SignatureAbility Ability => this.ability;

        public IAbilityCooldown AbilityCooldown => this.ability;

        public IAbilityCooldown Cooldown => this.ability;

        public float CooldownDuration => this.ability?.Duration ?? this.cooldownDuration;

        public bool IsEvolved => this.isEvolved;

        private void Awake()
        {
            this.selfHealth = this.GetComponent<IHasHealth>();
            this.ability = new SignatureAbility(this, this.signalBus, this.cooldownDuration);
        }

        public void Evolve(float cooldownReduction)
        {
            if (this.isEvolved)
            {
                return;
            }

            this.isEvolved = true;
            var next = Mathf.Max(0.5f, this.CooldownDuration - Mathf.Max(0f, cooldownReduction));
            this.SetCooldownDuration(next);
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
            if (this.inputGate == null || !this.inputGate.IsLocked)
            {
                if (this.abilityAction != null && this.abilityAction.WasPressedThisFrame())
                {
                    this.TryCast();
                }
            }

            this.ability?.Tick(Time.deltaTime);
        }

        public void SetCooldownDuration(float duration)
        {
            this.cooldownDuration = Mathf.Max(0f, duration);
            this.ability?.SetDuration(this.cooldownDuration);
        }

        /// <summary>
        /// Casts the signature pulse when ready. Returns false while cooling down.
        /// </summary>
        public bool TryCast()
        {
            if (this.ability == null || !this.ability.TryCast())
            {
                return false;
            }

            this.ApplyPulse();
            return true;
        }

        private void ApplyPulse()
        {
            var center = this.transform.position + (Vector3.up * this.heightOffset);
            var hitCount = Physics.OverlapSphereNonAlloc(
                center,
                this.radius,
                HitBuffer,
                this.hitMask,
                QueryTriggerInteraction.Ignore);

            var targets = new List<IHasHealth>(hitCount);
            for (var i = 0; i < hitCount; i++)
            {
                var hit = HitBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                var target = hit.GetComponentInParent<IHasHealth>();
                if (target != null)
                {
                    targets.Add(target);
                }
            }

            SignatureAbilityPulse.ApplyHits(this, this.selfHealth, targets, this.damage);
            SignatureAbilityPulseFeedback.Play(center, this.radius, this.pulseColor, this.pulseFeedbackDuration);
        }

        [ContextMenu("Force Cast")]
        private void ForceCast()
        {
            this.TryCast();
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
            this.damage = Mathf.Max(0f, this.damage);
            this.radius = Mathf.Max(0f, this.radius);
            this.pulseFeedbackDuration = Mathf.Max(0.05f, this.pulseFeedbackDuration);
            this.ability?.SetDuration(this.cooldownDuration);
        }

        private void OnDrawGizmosSelected()
        {
            if (!this.drawPulseGizmo)
            {
                return;
            }

            var center = this.transform.position + (Vector3.up * this.heightOffset);
            Gizmos.color = new Color(0.35f, 0.75f, 1f, 0.25f);
            Gizmos.DrawSphere(center, this.radius);
            Gizmos.color = new Color(0.35f, 0.75f, 1f, 0.9f);
            Gizmos.DrawWireSphere(center, this.radius);
        }
#endif
    }
}
