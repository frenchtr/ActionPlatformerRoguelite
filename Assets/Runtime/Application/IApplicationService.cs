using TravisRFrench.ActionPlatformerRoguelite.Runtime.MetaProgression;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Application
{
    public interface IApplicationService
    {
        IRunSession RunSession { get; }

        IMetaProgressionService MetaProgression { get; }
    }
}
