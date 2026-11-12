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
        private const float PoseEpsilonSqr = 0.0001f;

        public DoorState CurrentState => this.currentState;

        public bool IsLocked => this.isLocked;

        public event Action Opening;

        public event Action Opened;

        public event Action Closing;

        public event Action Closed;

        public event Action Locked;

        public event Action Unlocked;

        private void Awake()
        {
            this.ResolveDoorTransform();

            // Prefab/scene overrides can serialize Opening/Closing after a Play Mode session
            // while the leaf is still at the closed pose — reconcile before anything else runs.
            if (this.currentState is DoorState.Opening or DoorState.Closing)
            {
                this.currentState = DoorState.Closed;
            }

            this.ApplyPoseForCurrentState();
        }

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

        /// <summary>Instantly open without tweening — used when a room/gate must be passable immediately.</summary>
        public void SnapOpen()
        {
            this.isLocked = false;
            this.ResolveDoorTransform();
            this.StopActiveMotion();
            if (this.doorTransform != null)
            {
                this.doorTransform.localPosition = this.openTransition.Destination;
            }

            this.currentState = DoorState.Open;
            this.Opened?.Invoke();
        }

        [ContextMenu(nameof(Open))]
        [Button(nameof(Open))]
        public async UniTask Open()
        {
            if (this.isLocked)
            {
                return;
            }

            this.ResolveDoorTransform();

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

            if (this.doorTransform == null)
            {
                Debug.LogError("[Door] doorTransform is not assigned.", this);
                this.currentState = DoorState.Closed;
                return;
            }

            this.StopActiveMotion();

            // Use the ctor so cycles defaults to 1 (object initializers leave cycles=0).
            var tweenSettings = new TweenSettings(
                this.openTransition.Duration,
                this.openTransition.Ease);

            var tween = Tween.LocalPosition(
                this.doorTransform,
                this.openTransition.Destination,
                tweenSettings);
            this.activeMotion = tween.ToUniTask();
            await this.activeMotion;

            this.currentState = DoorState.Open;
            this.Opened?.Invoke();
        }

        [ContextMenu(nameof(Close))]
        [Button(nameof(Close))]
        public async UniTask Close()
        {
            this.ResolveDoorTransform();

            if ((this.currentState is DoorState.Closed or DoorState.Closing)
                && this.IsLeafAt(this.closeTransition.Destination))
            {
                this.currentState = DoorState.Closed;
                return;
            }

            this.currentState = DoorState.Closing;
            this.Closing?.Invoke();

            if (this.doorTransform == null)
            {
                Debug.LogError("[Door] doorTransform is not assigned.", this);
                this.currentState = DoorState.Closed;
                return;
            }

            this.StopActiveMotion();

            var tweenSettings = new TweenSettings(
                this.closeTransition.Duration,
                this.closeTransition.Ease);

            var tween = Tween.LocalPosition(
                this.doorTransform,
                this.closeTransition.Destination,
                tweenSettings);
            this.activeMotion = tween.ToUniTask();
            await this.activeMotion;

            this.currentState = DoorState.Closed;
            this.Closed?.Invoke();
        }

        private void ResolveDoorTransform()
        {
            if (this.doorTransform != null)
            {
                return;
            }

            var leaf = this.transform.Find("Door");
            if (leaf != null)
            {
                this.doorTransform = leaf;
            }
        }

        private void ApplyPoseForCurrentState()
        {
            if (this.doorTransform == null)
            {
                return;
            }

            this.doorTransform.localPosition = this.currentState == DoorState.Open
                ? this.openTransition.Destination
                : this.closeTransition.Destination;
        }

        private bool IsLeafAt(Vector3 localPosition)
        {
            return this.doorTransform != null
                   && (this.doorTransform.localPosition - localPosition).sqrMagnitude <= PoseEpsilonSqr;
        }

        private void StopActiveMotion()
        {
            if (this.doorTransform != null)
            {
                Tween.StopAll(this.doorTransform);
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
