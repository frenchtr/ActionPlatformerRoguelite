using TravisRFrench.ActionPlatformerRoguelite.Runtime.Run;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Application
{
    public interface IApplicationService
    {
        IRunSession RunSession { get; }
    }
}
