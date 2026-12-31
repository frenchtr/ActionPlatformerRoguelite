using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Application.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Content.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Domain.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Application.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run;
using TravisRFrench.ActionPlatformerRoguelite.Content.Run.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Run.StartingWeapons;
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
