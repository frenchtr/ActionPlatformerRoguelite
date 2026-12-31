using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using TravisRFrench.Signals;
using Unity.Cinemachine;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.ScreenShake;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake
{
    /// <summary>
    /// Fires Cinemachine Impulse for combat hits and defense impacts
    /// (timed block, parry deflect), scaled by kind, enemy tier, and amount.
    /// Dashes, swings, charges, beams, and leaps kick along the blow.
    /// Boss slam detonations use a second, longer impulse source.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CinemachineImpulseSource))]
    public sealed class ScreenShakeBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptablePlayerService playerService;

        [SerializeField]
        private CinemachineImpulseSource impulseSource;

        [SerializeField]
        private ScreenShakeIntensitySettings intensity = new();

        [SerializeField]
        private ScreenShakeVelocitySettings velocity = new();

        [SerializeField]
        private CinemachineImpulseSource heavyImpulseSource;

        [SerializeField]
        private ScreenShakeHeavyImpactSettings heavyImpact = new();

        private ISignalBus Bus => this.signalBus;

        private void Awake()
        {
            if (this.impulseSource == null)
            {
                this.impulseSource = this.GetComponent<CinemachineImpulseSource>();
            }

            this.ApplyHeavyEnvelope();
            // Hitstop nearly stops scaled time on a charge, beam, or slam that connects.
            // The bump curve is flat at t = 0, so a scaled clock holds the camera still
            // for the whole freeze and the hit reads as no shake.
            CinemachineImpulseManager.Instance.IgnoreTimeScale = true;
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Subscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.Bus?.Subscribe<AttackDeflectedSignal>(this.OnAttackDeflected);
            this.Bus?.Subscribe<EnemyAttackPhaseSignal>(this.OnEnemyAttackPhase);
            this.Bus?.Subscribe<WeaponImpactShakeSignal>(this.OnWeaponImpact);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Unsubscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.Bus?.Unsubscribe<AttackDeflectedSignal>(this.OnAttackDeflected);
            this.Bus?.Unsubscribe<EnemyAttackPhaseSignal>(this.OnEnemyAttackPhase);
            this.Bus?.Unsubscribe<WeaponImpactShakeSignal>(this.OnWeaponImpact);
        }

        private static Vector3 DirectionalVelocity(
            Vector3 direction,
            ScreenShakeVelocitySettings settings,
            float force)
        {
            if (direction.sqrMagnitude > 0.5f && settings.DirectionalSpeed > 0f)
            {
                return direction * (settings.DirectionalSpeed * force);
            }

            return settings.Sample() * force;
        }

        private void OnEnemyAttackPhase(EnemyAttackPhaseSignal signal)
        {
            if (!ScreenShakeHeavyImpact.ShouldShake(signal))
            {
                return;
            }

            var source = this.HasDistinctHeavySource() ? this.heavyImpulseSource : this.impulseSource;
            if (source == null)
            {
                return;
            }

            var settings = this.heavyImpact ?? new ScreenShakeHeavyImpactSettings();
            var velocitySettings = settings.Velocity ?? new ScreenShakeVelocitySettings();
            source.GenerateImpulseWithVelocity(SlamVelocity(velocitySettings));
        }

        /// <summary>
        /// Straight down at the heavy envelope's strongest drop. A missed slam still kicks.
        /// </summary>
        private static Vector3 SlamVelocity(ScreenShakeVelocitySettings settings)
        {
            var down = Mathf.Min(settings.Y.x, settings.Y.y);
            if (down > -0.01f)
            {
                down = -1.4f;
            }

            return new Vector3(0f, down, 0f);
        }

        private void ApplyHeavyEnvelope()
        {
            if (!this.HasDistinctHeavySource())
            {
                return;
            }

            var settings = this.heavyImpact ?? new ScreenShakeHeavyImpactSettings();
            var definition = this.heavyImpulseSource.ImpulseDefinition;
            definition.ImpulseChannel = 1;
            definition.ImpulseDuration = Mathf.Max(0.01f, settings.ImpulseDuration);
        }

        private bool HasDistinctHeavySource()
        {
            return this.heavyImpulseSource != null
                && !ReferenceEquals(this.heavyImpulseSource, this.impulseSource);
        }

        private void OnDamaged(DamagedSignal signal)
        {
            this.TryShake(ScreenShakeClassifier.Classify(signal, this.playerService));
        }

        private void OnCombatImpact(CombatImpactSignal signal)
        {
            var settings = this.intensity ?? new ScreenShakeIntensitySettings();
            this.TryShake(ScreenShakeClassifier.Classify(
                signal,
                this.playerService,
                settings.ParryReferenceAmount));
        }

        private void OnAttackDeflected(AttackDeflectedSignal signal)
        {
            var settings = this.intensity ?? new ScreenShakeIntensitySettings();
            this.TryShake(ScreenShakeClassifier.Classify(
                signal,
                settings.ParryReferenceAmount));
        }

        private void OnWeaponImpact(WeaponImpactShakeSignal signal)
        {
            if (this.impulseSource == null || signal.Force <= 0f)
            {
                return;
            }

            var settings = this.velocity ?? new ScreenShakeVelocitySettings();
            var direction = ScreenShakeDirection.ForHit(signal.Source, signal.Target as Component);
            this.impulseSource.GenerateImpulseWithVelocity(
                DirectionalVelocity(direction, settings, signal.Force));
        }

        private void TryShake(ScreenShakeClassifier.Result classification)
        {
            if (this.impulseSource == null || !classification.ShouldShake)
            {
                return;
            }

            var force = ScreenShakeIntensity.ComputeForce(
                classification.Kind,
                classification.Tier,
                classification.Amount,
                this.intensity);
            if (force <= 0f)
            {
                return;
            }

            var settings = this.velocity ?? new ScreenShakeVelocitySettings();
            var impulseVelocity = DirectionalVelocity(classification.Direction, settings, force);
            this.impulseSource.GenerateImpulseWithVelocity(impulseVelocity);
        }
    }
}
