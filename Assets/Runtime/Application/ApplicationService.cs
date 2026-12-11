using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Application
{
    /// <summary>
    /// Application-level ScriptableObject host. Initializes/disposes nested SignalBus,
    /// Audio, Time, RunSession, and MetaProgression — not player, UI, gold, or run lifecycle ports.
    /// </summary>
    [CreateAssetMenu(menuName = "Scriptables/Services/Application Service")]
    public class ApplicationService : ScriptableObject, IApplicationService
    {
        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptableAudioService audio;

        [SerializeField]
        private ScriptableTimeService time;

        [SerializeField]
        private RunSession runSession;

        [SerializeField]
        private MetaProgressionService metaProgression;

        public IRunSession RunSession => this.runSession;

        public IMetaProgressionService MetaProgression => this.metaProgression;

        public ISignalBus SignalBus => this.signalBus;

        public IAudioService Audio => this.audio;

        public ITimeService Time => this.time;

        public void Initialize()
        {
            this.signalBus?.Initialize();
            this.audio?.Initialize();
            this.time?.Initialize();
            this.metaProgression?.Initialize();
        }

        public void Dispose()
        {
            this.metaProgression?.Dispose();
            this.time?.Dispose();
            this.audio?.Dispose();
            this.signalBus?.Dispose();
        }
    }
}
