using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Application.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Content.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Homes;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Time;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Application
{
    /// <summary>
    /// Owns Initialize/Dispose for nested application ScriptableObjects only.
    /// Player, UI, gold, and run-lifecycle ports live on their own SerializeField services.
    /// Callers that only need audio still serialize <see cref="ScriptableAudioService"/> directly.
    /// </summary>
    public interface IApplicationService
    {
        IRunSession RunSession { get; }

        IMetaProgressionService MetaProgression { get; }

        ISignalBus SignalBus { get; }

        IAudioService Audio { get; }

        ITimeService Time { get; }
    }
}
