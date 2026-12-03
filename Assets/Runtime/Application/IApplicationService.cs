using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;
using TravisRFrench.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Application
{
    /// <summary>
    /// Owns Initialize/Dispose for nested application ScriptableObjects only.
    /// Player, UI, gold, and run-lifecycle ports live on their own SerializeField services.
    /// </summary>
    public interface IApplicationService
    {
        IRunSession RunSession { get; }

        IMetaProgressionService MetaProgression { get; }

        ISignalBus SignalBus { get; }
    }
}
