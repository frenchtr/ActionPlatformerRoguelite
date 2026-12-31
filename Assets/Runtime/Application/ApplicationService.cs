using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Application.Shops;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.Signals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Application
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

        [SerializeField]
        private ShopsService shops;

        public IRunSession RunSession => this.runSession;

        public IShops Shops => this.shops;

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
