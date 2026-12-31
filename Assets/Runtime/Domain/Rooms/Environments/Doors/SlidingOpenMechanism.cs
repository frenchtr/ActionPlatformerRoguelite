
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using PrimeTween;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors
{
    public class SlidingOpenMechanism : OpenMechanism
    {
        [SerializeField]
        private Transform leafTransform;
        [SerializeField]
        private Vector3 openPosition;
        [SerializeField]
        private TweenSettings openTransition;
        [SerializeField]
        private TweenSettings closedTransition;
        private Vector3 closedPosition;
        private Tween activeTween;

        private void Awake()
        {
            if (this.leafTransform == null)
            {
                throw new InvalidOperationException(
                    $"{nameof(SlidingOpenMechanism)} requires a leaf transform.");
            }

            this.closedPosition = this.leafTransform.localPosition;
        }

        public override UniTask Open(
            bool willAnimate = true,
            CancellationToken cancellationToken = default)
        {
            return this.MoveTo(
                this.openPosition,
                willAnimate,
                this.openTransition,
                cancellationToken);
        }

        public override UniTask Close(
            bool willAnimate = true,
            CancellationToken cancellationToken = default)
        {
            return this.MoveTo(
                this.closedPosition,
                willAnimate,
                this.closedTransition,
                cancellationToken);
        }

        private async UniTask MoveTo(
            Vector3 targetPosition,
            bool willAnimate,
            TweenSettings settings,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            this.StopActiveTween();

            if (!willAnimate)
            {
                this.leafTransform.localPosition = targetPosition;
                return;
            }

            var startingPosition = this.leafTransform.localPosition;
            var tween = Tween.LocalPosition(
                this.leafTransform,
                targetPosition,
                settings);
            this.activeTween = tween;

            if (!tween.isAlive)
            {
                return;
            }

            var completion = AutoResetUniTaskCompletionSource.Create();
            tween.OnComplete(() => completion.TrySetResult());

            using (cancellationToken.Register(() =>
            {
                tween.Stop();
                completion.TrySetCanceled(cancellationToken);
            }))
            {
                try
                {
                    await completion.Task;
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    this.StopActiveTween();
                    this.leafTransform.localPosition = startingPosition;
                    throw;
                }
            }
        }

        private void StopActiveTween()
        {
            if (!this.activeTween.isAlive)
            {
                return;
            }

            this.activeTween.Stop();
        }
    }
}
