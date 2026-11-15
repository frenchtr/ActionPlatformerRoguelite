using System;
using Cysharp.Threading.Tasks;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    /// <summary>
    /// Self-contained tweened door leaf. <see cref="DoorProximityController"/> decides when to open/close.
    /// </summary>
    public class Door : MonoBehaviour
    {
        [Header("State")]
        [ReadOnly]
        [SerializeField]
        private DoorState currentState = DoorState.Closed;

        [Header("Settings")]
        [SerializeField]
        private TransitionData openTransition;

        [SerializeField]
        private TransitionData closeTransition;

        [Header("Dependencies")]
        [SerializeField]
        private Transform leafTransform;

        private UniTask activeMotion = UniTask.CompletedTask;

        public DoorState CurrentState => this.currentState;

        public event Action Opening;
        public event Action Opened;
        public event Action Closing;
        public event Action Closed;

        private void Awake()
        {
            if (this.currentState is DoorState.Opening or DoorState.Closing)
            {
                this.currentState = DoorState.Closed;
            }

            this.SnapLeafToCurrentState();
        }

        [ContextMenu(nameof(Open))]
        [Button(nameof(Open))]
        public async UniTask Open(bool animate = true)
        {
            // Early-out only when state AND pose already match open — otherwise a stale
            // Opening/Open flag with a closed leaf would soft-lock the inspector Open button.
            if ((this.currentState is DoorState.Open or DoorState.Opening)
                && this.IsLeafAt(this.openTransition.Destination))
            {
                this.currentState = DoorState.Open;
                return;
            }

            this.currentState = DoorState.Opening;
            this.Opening?.Invoke();

            if (this.leafTransform == null)
            {
                Debug.LogError("[Door] leafTransform is not assigned.", this);
                this.currentState = DoorState.Closed;
                return;
            }

            this.StopActiveMotion();

            if (animate)
            {
                // Use the ctor so cycles defaults to 1 (object initializers leave cycles=0).
                var tweenSettings = new TweenSettings(
                    this.openTransition.Duration,
                    this.openTransition.Ease);

                var tween = Tween.LocalPosition(
                    this.leafTransform,
                    this.openTransition.Destination,
                    tweenSettings);
                this.activeMotion = tween.ToUniTask();
                await this.activeMotion;
            }
            else
            {
                this.leafTransform.localPosition = this.openTransition.Destination;
            }

            this.currentState = DoorState.Open;
            this.Opened?.Invoke();
        }

        [ContextMenu(nameof(Close))]
        [Button(nameof(Close))]
        public async UniTask Close(bool animate = true)
        {
            if ((this.currentState is DoorState.Closed or DoorState.Closing)
                && this.IsLeafAt(this.closeTransition.Destination))
            {
                this.currentState = DoorState.Closed;
                return;
            }

            this.currentState = DoorState.Closing;
            this.Closing?.Invoke();

            if (this.leafTransform == null)
            {
                Debug.LogError("[Door] leafTransform is not assigned.", this);
                this.currentState = DoorState.Closed;
                return;
            }

            this.StopActiveMotion();

            if (animate)
            {
                var tweenSettings = new TweenSettings(
                    this.closeTransition.Duration,
                    this.closeTransition.Ease);

                var tween = Tween.LocalPosition(
                    this.leafTransform,
                    this.closeTransition.Destination,
                    tweenSettings);
                this.activeMotion = tween.ToUniTask();
                await this.activeMotion;
            }
            else
            {
                this.leafTransform.localPosition = this.closeTransition.Destination;
            }

            this.currentState = DoorState.Closed;
            this.Closed?.Invoke();
        }

        private void SnapLeafToCurrentState()
        {
            if (this.leafTransform == null)
            {
                return;
            }

            this.leafTransform.localPosition = this.currentState == DoorState.Open
                ? this.openTransition.Destination
                : this.closeTransition.Destination;
        }

        private bool IsLeafAt(Vector3 localPosition)
        {
            return this.leafTransform != null
                   && (this.leafTransform.localPosition - localPosition).sqrMagnitude <= Mathf.Epsilon;
        }

        private void StopActiveMotion()
        {
            if (this.leafTransform != null)
            {
                Tween.StopAll(this.leafTransform);
            }

            this.activeMotion = UniTask.CompletedTask;
        }

        [Serializable]
        private struct TransitionData
        {
            public Vector3 Destination;
            public float Duration;
            public Ease Ease;
        }
    }
}
