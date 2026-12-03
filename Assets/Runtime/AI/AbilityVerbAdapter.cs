using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.AI
{
    /// <summary>
    /// Bridges a composed <see cref="Ability.Ability"/> pipeline into the AI <see cref="IAIVerb"/> seam,
    /// allowing AI graphs to execute player-style abilities without graph changes.
    /// </summary>
    public sealed class AbilityVerbAdapter : MonoBehaviour, IAIVerb
    {
        [SerializeField]
        private AIVerbTag verbTag;

        [SerializeField]
        private VerbFacingPolicy facingPolicy = VerbFacingPolicy.FacePlayerTarget;

        [SerializeField]
        private Ability.Ability ability;

        [SerializeField]
        private bool tickAbilityWhenUnbound = true;

        private AbilityCasterModule casterModule;

        public AIVerbTag VerbTag => this.verbTag;

        public VerbFacingPolicy FacingPolicy => this.facingPolicy;

        public Ability.Ability Ability => this.ability;

        public bool IsRunning => this.ability != null && this.ability.State != AbilityState.Idle;

        public bool CanActivate =>
            this.isActiveAndEnabled
            && this.ability != null
            && this.ability.State == AbilityState.Idle
            && this.ability.CanActivate();

        private void Awake()
        {
            if (this.ability == null)
            {
                this.ability = this.GetComponent<Ability.Ability>();
            }

            this.casterModule = this.GetComponentInParent<AbilityCasterModule>();
        }

        private void OnDisable()
        {
            this.Cancel();
        }

        private void Update()
        {
            if (!this.tickAbilityWhenUnbound || this.ability == null)
            {
                return;
            }

            if (this.casterModule != null && this.casterModule.ActiveAbility == this.ability)
            {
                return;
            }

            this.ability.Tick(Time.deltaTime);
        }

        public bool TryBegin()
        {
            if (!this.CanActivate)
            {
                return false;
            }

            return this.ability.TryActivate();
        }

        public void Cancel()
        {
            if (this.ability != null && this.ability.State != AbilityState.Idle)
            {
                this.ability.RequestStop();
            }
        }
    }
}
