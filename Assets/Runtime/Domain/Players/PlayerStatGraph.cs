using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    /// <summary>
    /// One player stat graph. Might is an input. Attack Power and Ability Power
    /// are derived from their bases plus Might times one global weight each.
    /// Ability Radius stays an independent input.
    /// </summary>
    public sealed class PlayerStatGraph : IPlayerStats
    {
        public const float DefaultAttackWeight = 1f;

        public const float DefaultAbilityWeight = 0.5f;

        private readonly Stat might = new();
        private readonly Stat attackPower = new();
        private readonly Stat abilityPower = new();
        private readonly Stat abilityRadius = new();
        private readonly StatView attackPowerView;
        private readonly StatView abilityPowerView;
        private readonly StatView abilityRadiusView;
        private float attackWeight = DefaultAttackWeight;
        private float abilityWeight = DefaultAbilityWeight;
        private bool recomputing;
        private bool passQueued;

        public PlayerStatGraph()
        {
            this.attackPowerView = new StatView(this.attackPower);
            this.abilityPowerView = new StatView(this.abilityPower);
            this.abilityRadiusView = new StatView(this.abilityRadius);
            this.might.Changed += this.OnInputChanged;
            this.attackPower.Changed += this.OnInputChanged;
            this.abilityPower.Changed += this.OnInputChanged;
            this.abilityRadius.Changed += this.OnInputChanged;
            this.Recompute();
        }

        public event Action Changed;

        public IStat Might => this.might;

        public IStat AttackPower => this.attackPower;

        public IStat AbilityPower => this.abilityPower;

        public IStat AbilityRadius => this.abilityRadius;

        public IStat AttackPowerView => this.attackPowerView;

        public IStat AbilityPowerView => this.abilityPowerView;

        public IStat AbilityRadiusView => this.abilityRadiusView;

        public float AttackWeight
        {
            get => this.attackWeight;
            set
            {
                this.attackWeight = value;
                this.Recompute();
            }
        }

        public float AbilityWeight
        {
            get => this.abilityWeight;
            set
            {
                this.abilityWeight = value;
                this.Recompute();
            }
        }

        internal Stat AttackPowerStat => this.attackPower;

        internal Stat AbilityPowerStat => this.abilityPower;

        internal Stat AbilityRadiusStat => this.abilityRadius;

        internal Stat MightStat => this.might;

        public void SetAttackPowerBase(float weaponBase)
        {
            this.attackPower.Base = weaponBase;
        }

        public void SetAbilityPowerBase(float characterBase)
        {
            this.abilityPower.Base = characterBase;
        }

        public void SetAbilityRadiusBase(float radiusBase)
        {
            this.abilityRadius.Base = radiusBase;
        }

        public void Recompute()
        {
            if (this.recomputing)
            {
                this.passQueued = true;
                return;
            }

            this.recomputing = true;
            try
            {
                do
                {
                    this.passQueued = false;
                    this.might.Recalculate();
                    this.abilityRadius.Recalculate();
                    this.attackPower.DerivedFlat = this.might.Value * this.attackWeight;
                    this.abilityPower.DerivedFlat = this.might.Value * this.abilityWeight;
                    this.attackPower.Recalculate();
                    this.abilityPower.Recalculate();
                }
                while (this.passQueued);
            }
            finally
            {
                this.recomputing = false;
            }

            this.Changed?.Invoke();
        }

        private void OnInputChanged()
        {
            if (this.recomputing)
            {
                return;
            }

            this.Recompute();
        }
    }
}
