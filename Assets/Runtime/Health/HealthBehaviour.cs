using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health
{
    public class HealthBehaviour : MonoBehaviour, IHasHealth
    {
        [Header("Base Values")]
        [SerializeField]
        private float baseMaximum = 100f;
        [Header("Dependencies")]
        [SerializeField]
        private ScriptableSignalBus signalBus;
        private Health health;

        public Health Health => this.health;

        IHealth IHasHealth.Health => this.health;

        private void Awake()
        {
            this.health = new Health(this, this.signalBus, this.baseMaximum);
        }

        private void Start()
        {
            this.health.Reset();
        }

        private void OnDestroy()
        {
            this.health?.Dispose();
        }
    }
}
