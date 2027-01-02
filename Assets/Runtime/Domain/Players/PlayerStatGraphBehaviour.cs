using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    /// <summary>
    /// Scene owner of the player stat graph. Character bases and Might weights
    /// live here. Weapon swap writes the Attack Power base.
    /// </summary>
    [DefaultExecutionOrder(-3900)]
    public sealed class PlayerStatGraphBehaviour : MonoBehaviour, IPlayerStats
    {
        [SerializeField]
        private float abilityPowerBase = 22f;

        [SerializeField]
        private float abilityRadiusBase = 2.2f;

        [SerializeField]
        private float attackWeight = PlayerStatGraph.DefaultAttackWeight;

        [SerializeField]
        private float abilityWeight = PlayerStatGraph.DefaultAbilityWeight;

        private PlayerStatGraph graph;

        public event Action Changed
        {
            add
            {
                this.EnsureGraph();
                this.graph.Changed += value;
            }

            remove
            {
                if (this.graph != null)
                {
                    this.graph.Changed -= value;
                }
            }
        }

        public PlayerStatGraph Graph
        {
            get
            {
                this.EnsureGraph();
                return this.graph;
            }
        }

        public IStat Might => this.Graph.Might;

        public IStat AttackPower => this.Graph.AttackPower;

        public IStat AbilityPower => this.Graph.AbilityPower;

        public IStat AbilityRadius => this.Graph.AbilityRadius;

        public IStat GetKeyword(IKeyword keyword)
        {
            return this.Graph.GetKeyword(keyword);
        }

        public float ScaleKeyword(IKeyword keyword, float baseValue)
        {
            return this.Graph.ScaleKeyword(keyword, baseValue);
        }

        public IStat AttackPowerView => this.Graph.AttackPowerView;

        public IStat AbilityPowerView => this.Graph.AbilityPowerView;

        public IStat AbilityRadiusView => this.Graph.AbilityRadiusView;

        private void Awake()
        {
            this.EnsureGraph();
        }

        public void SetAttackPowerBase(float weaponBase)
        {
            this.EnsureGraph();
            this.graph.SetAttackPowerBase(weaponBase);
        }

        public void ApplyCharacterBases(float abilityPower, float abilityRadius)
        {
            this.abilityPowerBase = abilityPower;
            this.abilityRadiusBase = abilityRadius;
            if (this.graph != null)
            {
                this.graph.SetAbilityPowerBase(abilityPower);
                this.graph.SetAbilityRadiusBase(abilityRadius);
            }
        }

        public static PlayerStatGraphBehaviour ResolveOrAdd(GameObject owner)
        {
            if (owner == null)
            {
                return null;
            }

            var graph = owner.GetComponent<PlayerStatGraphBehaviour>();
            if (graph == null)
            {
                graph = owner.AddComponent<PlayerStatGraphBehaviour>();
            }

            graph.EnsureGraph();
            return graph;
        }

        internal void EnsureGraph()
        {
            if (this.graph != null)
            {
                return;
            }

            this.graph = new PlayerStatGraph
            {
                AttackWeight = this.attackWeight,
                AbilityWeight = this.abilityWeight,
            };
            this.graph.SetAbilityPowerBase(this.abilityPowerBase);
            this.graph.SetAbilityRadiusBase(this.abilityRadiusBase);
        }
    }
}
