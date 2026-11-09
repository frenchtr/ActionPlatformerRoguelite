using System.Collections;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy
{
    /// <summary>
    /// Despawns after <see cref="DiedSignal"/>. Combat behaviours are disabled by composition
    /// (serialized list) rather than hard-coded component lookups.
    /// Destruction waits until after FixedUpdate so KCC motors unregister safely.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public class EnemyDeath : MonoBehaviour
    {
        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private Behaviour[] disableOnDeath;

        private bool isDying;
        private ISignalBus Bus => this.signalBus;

        private void Awake()
        {
            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }

            if (this.disableOnDeath == null || this.disableOnDeath.Length == 0)
            {
                this.disableOnDeath = new Behaviour[]
                {
                    this.GetComponent<EnemyContactDamage>(),
                    this.GetComponent<EnemySlashAttack>(),
                    this.GetComponent<EnemyPatrolBrain>(),
                };
            }
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DiedSignal>(this.OnDied);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DiedSignal>(this.OnDied);
        }

        private void OnDied(DiedSignal signal)
        {
            if (this.isDying || !ReferenceEquals(signal.Target, this.healthBehaviour))
            {
                return;
            }

            this.isDying = true;
            this.DisableCombatBehaviours();
            this.StartCoroutine(this.DespawnAfterSimulation());
        }

        private void DisableCombatBehaviours()
        {
            if (this.disableOnDeath == null)
            {
                return;
            }

            for (var i = 0; i < this.disableOnDeath.Length; i++)
            {
                if (this.disableOnDeath[i] != null)
                {
                    this.disableOnDeath[i].enabled = false;
                }
            }
        }

        private IEnumerator DespawnAfterSimulation()
        {
            yield return new WaitForFixedUpdate();
            if (this != null && this.gameObject != null)
            {
                Destroy(this.gameObject);
            }
        }
    }
}
