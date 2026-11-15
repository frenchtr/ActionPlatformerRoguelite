using System.Collections;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Elite;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Enemy
{
    /// <summary>
    /// Despawns the enemy after death. Destruction is deferred until after the current
    /// FixedUpdate so KinematicCharacterSystem is not mid-iteration when the motor unregisters.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public class EnemyDeath : MonoBehaviour
    {
        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private bool isDying;
        private ISignalBus Bus => this.signalBus;

        private void Awake()
        {
            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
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
            Debug.Log($"[EnemyDeath] {this.name} died (despawn deferred)", this);
            this.StartCoroutine(this.DespawnAfterSimulation());
        }

        private void DisableCombatBehaviours()
        {
            // Leave KinematicCharacterMotor enabled until despawn — disabling it here would
            // unregister mid-KinematicCharacterSystem.Simulate and blow the motor list.
            var contact = this.GetComponent<EnemyContactDamage>();
            if (contact != null)
            {
                contact.enabled = false;
            }

            var slash = this.GetComponent<EnemySlashAttack>();
            if (slash != null)
            {
                slash.enabled = false;
            }

            var patrol = this.GetComponent<EnemyPatrolBrain>();
            if (patrol != null)
            {
                patrol.enabled = false;
            }

            var elite = this.GetComponent<EliteController>();
            if (elite != null)
            {
                elite.enabled = false;
            }

            var bossContact = this.GetComponent<BossContactDamage>();
            if (bossContact != null)
            {
                bossContact.enabled = false;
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
