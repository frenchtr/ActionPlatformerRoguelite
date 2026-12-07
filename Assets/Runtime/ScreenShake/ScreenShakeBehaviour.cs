using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.CombatImpact;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.Signals;
using Unity.Cinemachine;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake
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
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Subscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.Bus?.Subscribe<AttackDeflectedSignal>(this.OnAttackDeflected);
            this.Bus?.Subscribe<EnemyAttackPhaseSignal>(this.OnEnemyAttackPhase);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Unsubscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.Bus?.Unsubscribe<AttackDeflectedSignal>(this.OnAttackDeflected);
            this.Bus?.Unsubscribe<EnemyAttackPhaseSignal>(this.OnEnemyAttackPhase);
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
            if (!this.HasDistinctHeavySource() || !ScreenShakeHeavyImpact.ShouldShake(signal))
            {
                return;
            }

            var settings = this.heavyImpact ?? new ScreenShakeHeavyImpactSettings();
            var velocitySettings = settings.Velocity ?? new ScreenShakeVelocitySettings();
            this.heavyImpulseSource.GenerateImpulseWithVelocity(velocitySettings.Sample());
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
