using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors
{
    public class Openable : IOpenable
    {
        private readonly IOpenMechanism mechanism;
        private CancellationTokenSource activeCancellation;
        private int transitionVersion;

        public OpenState State { get; private set; } =
            OpenState.Closed;

        public bool IsOpen => this.State == OpenState.Open;
        public bool IsClosed => this.State == OpenState.Closed;

        public Openable(IOpenMechanism mechanism)
        {
            this.mechanism = mechanism
                ?? throw new ArgumentNullException(nameof(mechanism));
        }

        public UniTask Open(
            bool willAnimate = true,
            CancellationToken cancellationToken = default)
        {
            if (this.State is OpenState.Open or OpenState.Opening)
            {
                return UniTask.CompletedTask;
            }

            return this.RunTransition(
                OpenState.Opening,
                OpenState.Open,
                opening: true,
                willAnimate,
                cancellationToken);
        }

        public UniTask Close(
            bool willAnimate = true,
            CancellationToken cancellationToken = default)
        {
            if (this.State is OpenState.Closed or OpenState.Closing)
            {
                return UniTask.CompletedTask;
            }

            return this.RunTransition(
                OpenState.Closing,
                OpenState.Closed,
                opening: false,
                willAnimate,
                cancellationToken);
        }

        private async UniTask RunTransition(
            OpenState transitionalState,
            OpenState completedState,
            bool opening,
            bool willAnimate,
            CancellationToken cancellationToken)
        {
            var version = ++this.transitionVersion;
            this.CancelActive();

            this.State = transitionalState;
            var transitionCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            this.activeCancellation = transitionCancellation;

            try
            {
                if (opening)
                {
                    await this.mechanism.Open(willAnimate, transitionCancellation.Token);
                }
                else
                {
                    await this.mechanism.Close(willAnimate, transitionCancellation.Token);
                }

                if (version != this.transitionVersion)
                {
                    return;
                }

                this.State = completedState;
            }
            catch (OperationCanceledException) when (version != this.transitionVersion)
            {
            }
            catch
            {
                if (version == this.transitionVersion)
                {
                    this.State = opening ? OpenState.Closed : OpenState.Open;
                }

                throw;
            }
            finally
            {
                if (version == this.transitionVersion)
                {
                    this.activeCancellation = null;
                    transitionCancellation.Dispose();
                }
            }
        }

        private void CancelActive()
        {
            var cancellation = this.activeCancellation;
            if (cancellation == null)
            {
                return;
            }

            this.activeCancellation = null;
            cancellation.Cancel();
            cancellation.Dispose();
        }
    }
}
