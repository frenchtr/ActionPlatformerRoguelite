using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health
{
    public class HealthBehaviour : MonoBehaviour, IHasHealth
    {
        [Header("Base Values")]
        [SerializeField]
        private float baseMaximum = 100f;

        [SerializeField]
        private bool isInvulnerable;

        [Header("Dependencies")]
        [SerializeField]
        private ScriptableSignalBus signalBus;

        private Health health;

        public Health Health => this.health;

        /// <summary>
        /// Effective invulnerability. Forwards to live <see cref="Health"/> when present.
        /// The setter writes the sticky latch (serialized default / god mode).
        /// </summary>
        public bool IsInvulnerable
        {
            get => this.health != null ? this.health.IsInvulnerable : this.isInvulnerable;
            set
            {
                this.isInvulnerable = value;
                if (this.health != null)
                {
                    this.health.IsInvulnerable = value;
                }
            }
        }

        IHealth IHasHealth.Health => this.health;

        private void Awake()
        {
            this.health = new Health(this, this.signalBus, this.baseMaximum)
            {
                IsInvulnerable = this.isInvulnerable,
            };
        }

        private void Start()
        {
            this.health.Reset();
        }

        private void OnDestroy()
        {
            this.health?.Dispose();
        }

        private void OnValidate()
        {
            if (this.health != null)
            {
                this.health.IsInvulnerable = this.isInvulnerable;
            }
        }
    }
}
