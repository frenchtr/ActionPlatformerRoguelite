using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Environments
{
    public abstract class OpenMechanism : MonoBehaviour, IOpenMechanism
    {
        public abstract UniTask Open(bool willAnimate = true, CancellationToken cancellationToken = default);
        public abstract UniTask Close(bool willAnimate = true, CancellationToken cancellationToken = default);
    }
}
