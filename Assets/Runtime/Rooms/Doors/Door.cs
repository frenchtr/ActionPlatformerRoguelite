using System;
using Cysharp.Threading.Tasks;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Rooms.Doors
{
    /// <summary>
    /// Self-contained tweened door: open, close, lock, unlock.
    /// Other components decide when those happen.
    /// </summary>
    public class Door : MonoBehaviour
    {
        [Header("State")]
        [ReadOnly]
        [SerializeField]
        private DoorState currentState = DoorState.Closed;

        [ReadOnly]
        [SerializeField]
        private bool isLocked;

        [Header("Settings")]
        [SerializeField]
        private TransitionData openTransition;

        [SerializeField]
        private TransitionData closeTransition;

        [Header("Dependencies")]
        [SerializeField]
        private Transform doorTransform;

        private UniTask activeMotion = UniTask.CompletedTask;

        public DoorState CurrentState => this.currentState;

        public bool IsLocked => this.isLocked;

        public event Action Opening;

        public event Action Opened;

        public event Action Closing;

        public event Action Closed;

        public event Action Locked;

        public event Action Unlocked;

        /// <summary>Close and reject further opens until unlocked.</summary>
        public void Lock()
        {
            if (this.isLocked)
            {
                _ = this.Close();
                return;
            }

            this.isLocked = true;
            this.Locked?.Invoke();
            _ = this.Close();
        }

        /// <summary>Allow opens again. Does not open on its own.</summary>
        public void Unlock()
        {
            if (!this.isLocked)
            {
                return;
            }

            this.isLocked = false;
            this.Unlocked?.Invoke();
        }

        [ContextMenu(nameof(Open))]
        [Button(nameof(Open))]
        public async UniTask Open()
        {
            if (this.isLocked)
            {
                return;
            }

            if (this.currentState is DoorState.Open or DoorState.Opening)
            {
                return;
            }

            this.currentState = DoorState.Opening;
            this.Opening?.Invoke();

            var tweenSettings = new TweenSettings
            {
                duration = this.openTransition.Duration,
                ease = this.openTransition.Ease,
                startDelay = 0f,
                endDelay = 0f,
            };

            this.activeMotion = Tween.LocalPosition(
                this.doorTransform,
                this.openTransition.Destination,
                tweenSettings).ToUniTask();
            await this.activeMotion;

            this.currentState = DoorState.Open;
            this.Opened?.Invoke();
        }

        [ContextMenu(nameof(Close))]
        [Button(nameof(Close))]
        public async UniTask Close()
        {
            if (this.currentState is DoorState.Closed or DoorState.Closing)
            {
                return;
            }

            this.currentState = DoorState.Closing;
            this.Closing?.Invoke();

            var tweenSettings = new TweenSettings
            {
                duration = this.closeTransition.Duration,
                ease = this.closeTransition.Ease,
                startDelay = 0f,
                endDelay = 0f,
            };

            this.activeMotion = Tween.LocalPosition(
                this.doorTransform,
                this.closeTransition.Destination,
                tweenSettings).ToUniTask();
            await this.activeMotion;

            this.currentState = DoorState.Closed;
            this.Closed?.Invoke();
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
