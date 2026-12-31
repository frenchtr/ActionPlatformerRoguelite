using TravisRFrench.ActionPlatformerRoguelite.Domain.Ability;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.AI
{
    /// <summary>
    /// Bridges a composed <see cref="Ability.Ability"/> pipeline into <see cref="AIVerbBase"/>,
    /// allowing AI graphs and Blackboard verb slots to execute player-style abilities.
    /// </summary>
    public sealed class AbilityVerbAdapter : AIVerbBase
    {
        [SerializeField]
        private Ability.Ability ability;

        [SerializeField]
        private bool tickAbilityWhenUnbound = true;

        private AbilityCasterModule casterModule;

        public Ability.Ability Ability => this.ability;

        public override bool IsRunning => this.ability != null && this.ability.State != AbilityState.Idle;

        public override bool CanActivate =>
            this.isActiveAndEnabled
            && this.ability != null
            && this.ability.State == AbilityState.Idle
            && this.ability.CanActivate();

        private void Reset()
        {
            this.facingPolicy = VerbFacingPolicy.FacePlayerTarget;
        }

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

            this.ability.Tick(UnityEngine.Time.deltaTime);
        }

        public override bool TryBegin()
        {
            if (!this.CanActivate)
            {
                return false;
            }

            return this.ability.TryActivate();
        }

        public override void Cancel()
        {
            if (this.ability != null && this.ability.State != AbilityState.Idle)
            {
                this.ability.RequestStop();
            }
        }
    }
}
