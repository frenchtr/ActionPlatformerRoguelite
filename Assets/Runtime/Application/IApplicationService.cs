using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Application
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
