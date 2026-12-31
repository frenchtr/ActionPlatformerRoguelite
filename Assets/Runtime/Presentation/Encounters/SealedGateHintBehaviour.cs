using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Core.Signals;

using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters
{
    /// <summary>
    /// Scene host that owns <see cref="SealedGateHintRules"/> for the lifetime of the seal.
    /// </summary>
    public sealed class SealedGateHintBehaviour : MonoBehaviour
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        private SealedGateHintRules rules;

        public SealedGateHintRules Rules => this.rules;

        private void OnEnable()
        {
            ISignalBus bus = this.signalBus != null
                ? this.signalBus
                : SignalBusAccess.Current;

            if (bus == null)
            {
                Debug.LogWarning("[SealedGateHintBehaviour] Missing SignalBus.", this);
                return;
            }

            this.rules?.Dispose();
            this.rules = new SealedGateHintRules(bus);
        }

        private void OnDisable()
        {
            this.rules?.Dispose();
            this.rules = null;
        }
    }
}
