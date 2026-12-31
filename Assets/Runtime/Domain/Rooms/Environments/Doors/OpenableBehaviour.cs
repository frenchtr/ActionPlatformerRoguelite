using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors
{
    public class OpenableBehaviour : MonoBehaviour, IOpenable
    {
        private IOpenable openable;

        OpenState IOpenable.State => this.openable.State;

        public bool IsOpen => this.openable.State == OpenState.Open;
        public bool IsClosed => this.openable.State == OpenState.Closed;

        public void Initialize(IOpenable openable)
        {
            this.openable = openable
                            ?? throw new ArgumentNullException(nameof(openable));
        }

        UniTask IOpenable.Open(
            bool willAnimate = true,
            CancellationToken cancellationToken = default)
        {
            return this.openable.Open(willAnimate, cancellationToken);
        }

        UniTask IOpenable.Close(
            bool willAnimate = true,
            CancellationToken cancellationToken = default)
        {
            return this.openable.Close(willAnimate, cancellationToken);
        }
    }
}
