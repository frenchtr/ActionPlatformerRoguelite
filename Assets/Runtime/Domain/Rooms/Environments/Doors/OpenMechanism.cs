using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors
{
    public abstract class OpenMechanism : MonoBehaviour, IOpenMechanism
    {
        public abstract UniTask Open(bool willAnimate = true, CancellationToken cancellationToken = default);
        public abstract UniTask Close(bool willAnimate = true, CancellationToken cancellationToken = default);
    }
}
