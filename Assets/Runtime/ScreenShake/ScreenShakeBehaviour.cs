using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;
using TravisRFrench.Signals;
using Unity.Cinemachine;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.ScreenShake
{
    /// <summary>
    /// Listens for combat damage and fires a Cinemachine Impulse scaled by
    /// attack kind, enemy tier, and damage amount.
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
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DamagedSignal>(this.OnDamaged);
        }

        private void OnDamaged(DamagedSignal signal)
        {
            if (this.impulseSource == null)
            {
                return;
            }

            var classification = ScreenShakeClassifier.Classify(signal, this.playerService);
            if (!classification.ShouldShake)
            {
                return;
            }

            var force = ScreenShakeIntensity.ComputeForce(
                classification.Kind,
                classification.Tier,
                signal.Amount,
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
