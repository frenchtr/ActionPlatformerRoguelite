using System.Collections;
using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.Signals;
using Unity.Behavior;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies
{
    /// <summary>
    /// Despawns the enemy after death. Destruction is deferred until after the current
    /// FixedUpdate so KinematicCharacterSystem is not mid-iteration when the motor unregisters.
    /// An airborne corpse keeps that motor until it lands, then the death pose freezes it.
    /// </summary>
    [RequireComponent(typeof(HealthBehaviour))]
    public class EnemyDeath : MonoBehaviour
    {
        /// <summary>
        /// How long an airborne corpse may keep simulating before the death pose freezes it.
        /// Long enough to drop from an arena ceiling under the authored gravity, and short
        /// enough that a body over a gap still despawns.
        /// </summary>
        internal const float MaxAirborneSeconds = 3f;

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private float deathPoseSeconds;

        private bool isDying;
        private bool holdDespawn;
        private bool releaseDespawn;
        private ISignalBus Bus => this.signalBus;

        /// <summary>
        /// Keeps the corpse in the world until <see cref="ReleaseDespawn"/>.
        /// Call before the death signal so the despawn coroutine observes the hold.
        /// </summary>
        public void HoldDespawn()
        {
            this.holdDespawn = true;
        }

        /// <summary>Allows a held corpse to despawn after the next physics step.</summary>
        public void ReleaseDespawn()
        {
            this.releaseDespawn = true;
        }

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
            var agent = this.GetComponent<BehaviorGraphAgent>();
            if (agent != null)
            {
                agent.End();
                agent.enabled = false;
            }

            var aiBehaviours = this.GetComponents<IAIBehaviour>();
            for (var i = 0; i < aiBehaviours.Length; i++)
            {
                aiBehaviours[i]?.Cancel();
            }

            var motionModule = this.GetComponent<AIMotionModule>();
            if (motionModule != null)
            {
                motionModule.CancelMotion();
            }

            var bridge = this.GetComponent<AICommandBridge>();
            if (bridge != null)
            {
                bridge.Stop();
                bridge.enabled = false;
            }

            var targetSensor = this.GetComponent<PlayerTargetSensor>();
            if (targetSensor != null)
            {
                targetSensor.enabled = false;
            }

            var phaseSensor = this.GetComponent<CombatPhaseSensor>();
            if (phaseSensor != null)
            {
                phaseSensor.enabled = false;
            }
        }

        /// <summary>
        /// Airborne deaths keep the motor so gravity can bring the corpse down.
        /// A grounded death, a missing motor, or a fall that outlasts <see cref="MaxAirborneSeconds"/> freezes.
        /// </summary>
        internal static bool ShouldKeepFalling(KinematicCharacterMotor motor, float fallElapsed)
        {
            return motor != null
                && motor.enabled
                && !motor.GroundingStatus.IsStableOnGround
                && fallElapsed < MaxAirborneSeconds;
        }

        private IEnumerator DespawnAfterSimulation()
        {
            yield return new WaitForFixedUpdate();
            if (!this.holdDespawn && this.deathPoseSeconds > 0f)
            {
                var motor = this.GetComponent<KinematicCharacterMotor>();
                var fallElapsed = 0f;
                while (ShouldKeepFalling(motor, fallElapsed))
                {
                    fallElapsed += UnityEngine.Time.fixedDeltaTime;
                    yield return new WaitForFixedUpdate();
                }

                if (motor != null)
                {
                    motor.BaseVelocity = Vector3.zero;
                    motor.enabled = false;
                }

                var elapsed = 0f;
                var realtime = 0f;
                while (elapsed < this.deathPoseSeconds && realtime < this.deathPoseSeconds + 0.5f)
                {
                    elapsed += UnityEngine.Time.deltaTime;
                    realtime += UnityEngine.Time.unscaledDeltaTime;
                    yield return null;
                }
            }

            while (this.holdDespawn && !this.releaseDespawn)
            {
                yield return null;
            }

            // Offering pause sets timeScale to 0, and FixedUpdate does not run then.
            // Destroy is safe in that case: the motor simulation is not iterating.
            if (this.holdDespawn && UnityEngine.Time.timeScale > 0f)
            {
                yield return new WaitForFixedUpdate();
            }

            if (this != null && this.gameObject != null)
            {
                Destroy(this.gameObject);
            }
        }
    }
}
