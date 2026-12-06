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

        private ISignalBus Bus => this.signalBus;

        private void Awake()
        {
            if (this.impulseSource == null)
            {
                this.impulseSource = this.GetComponent<CinemachineImpulseSource>();
            }
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Subscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.Bus?.Subscribe<AttackDeflectedSignal>(this.OnAttackDeflected);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
            this.Bus?.Unsubscribe<CombatImpactSignal>(this.OnCombatImpact);
            this.Bus?.Unsubscribe<AttackDeflectedSignal>(this.OnAttackDeflected);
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
            var impulseVelocity = settings.Sample() * force;
            this.impulseSource.GenerateImpulseWithVelocity(impulseVelocity);
        }
    }
}
