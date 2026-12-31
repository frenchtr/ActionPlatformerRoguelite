using System.Threading;
using Cysharp.Threading.Tasks;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors
{
    public interface IOpenable
    {
        OpenState State { get; }
        
        UniTask Open(bool willAnimate = true, CancellationToken cancellationToken = default);
        UniTask Close(bool willAnimate = true, CancellationToken cancellationToken = default);
    }
}
