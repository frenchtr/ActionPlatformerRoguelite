using System.Threading;
using Cysharp.Threading.Tasks;
using NUnit.Framework;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Rooms.Environments;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors.Tests.EditMode
{
    public class OpenableTests
    {
        [Test]
        public async System.Threading.Tasks.Task Open_WhenClosed_EndsOpen()
        {
            var openable = new Openable(new ImmediateMechanism());

            await openable.Open(willAnimate: false);

            Assert.That(openable.State, Is.EqualTo(OpenState.Open));
            Assert.That(openable.IsOpen, Is.True);
        }

        [Test]
        public async System.Threading.Tasks.Task Close_WhenOpen_EndsClosed()
        {
            var openable = new Openable(new ImmediateMechanism());
            await openable.Open(willAnimate: false);

            await openable.Close(willAnimate: false);

            Assert.That(openable.State, Is.EqualTo(OpenState.Closed));
            Assert.That(openable.IsClosed, Is.True);
        }

        [Test]
        public async System.Threading.Tasks.Task Close_DuringOpen_ReversesAndFinishesClosed()
        {
            var mechanism = new HoldMechanism();
            var openable = new Openable(mechanism);

            var opening = openable.Open();
            await openable.Close(willAnimate: false);
            await opening;

            Assert.That(mechanism.Opens, Is.EqualTo(1));
            Assert.That(mechanism.Closes, Is.EqualTo(1));
            Assert.That(openable.State, Is.EqualTo(OpenState.Closed));
        }

        [Test]
        public async System.Threading.Tasks.Task Open_WhileOpening_DoesNotRestart()
        {
            var mechanism = new HoldMechanism();
            var openable = new Openable(mechanism);

            var opening = openable.Open();
            await openable.Open();
            await openable.Close(willAnimate: false);
            await opening;

            Assert.That(mechanism.Opens, Is.EqualTo(1));
        }

        private sealed class ImmediateMechanism : IOpenMechanism
        {
            public UniTask Open(bool willAnimate = true, CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return UniTask.CompletedTask;
            }

            public UniTask Close(bool willAnimate = true, CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();
                return UniTask.CompletedTask;
            }
        }

        private sealed class HoldMechanism : IOpenMechanism
        {
            public int Opens { get; private set; }

            public int Closes { get; private set; }

            public async UniTask Open(bool willAnimate = true, CancellationToken cancellationToken = default)
            {
                this.Opens++;
                cancellationToken.ThrowIfCancellationRequested();

                var pending = new UniTaskCompletionSource();
                using (cancellationToken.Register(
                    state => ((UniTaskCompletionSource)state).TrySetCanceled(),
                    pending))
                {
                    await pending.Task;
                }
            }

            public UniTask Close(bool willAnimate = true, CancellationToken cancellationToken = default)
            {
                this.Closes++;
                cancellationToken.ThrowIfCancellationRequested();
                return UniTask.CompletedTask;
            }
        }
    }
}
