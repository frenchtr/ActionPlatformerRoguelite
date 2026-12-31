using System;
using Cysharp.Threading.Tasks;
using PrimeTween;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.Signals;
using UnityEngine;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Environments.Doors;
using TravisRFrench.ActionPlatformerRoguelite.Core.Signals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms.Doors
{
    /// <summary>
    /// Self-contained tweened door leaf. <see cref="DoorProximityController"/> decides when to open/close.
    /// </summary>
    public class Door : MonoBehaviour, IOpenable, ILockable
    {
        [Header("State")]
        [ReadOnly]
        [SerializeField]
        private DoorState currentState = DoorState.Closed;

        [SerializeField]
        private bool isLocked;

        [Header("Settings")]
        [SerializeField]
        private TransitionData openTransition;

        [SerializeField]
        private TransitionData closeTransition;

        [Header("Dependencies")]
        [SerializeField]
        private Transform leafTransform;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        private const string LockBlockerName = "LockBlocker";

        private UniTask activeMotion = UniTask.CompletedTask;
        private BoxCollider lockBlocker;
        private int motionVersion;

        public DoorState CurrentState => this.currentState;

        public bool IsOpen => this.currentState == DoorState.Open;

        public bool IsLocked => this.isLocked;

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
            this.SyncLockBlocker();
        }

        public void Lock(bool animate = true)
        {
            var wasLocked = this.isLocked;
            this.isLocked = true;
            this.SyncLockBlocker();

            _ = this.Close(animate);

            if (!wasLocked)
            {
                this.ResolveBus()?.Publish(new DoorLockedSignal { Target = this });
            }
        }

        public void Unlock()
        {
            if (!this.isLocked)
            {
                return;
            }

            this.isLocked = false;
            this.SyncLockBlocker();
            this.ResolveBus()?.Publish(new DoorUnlockedSignal { Target = this });
        }

        [ContextMenu(nameof(Open))]
        [Button(nameof(Open))]
        public async UniTask Open(bool animate = true)
        {
            if (this.isLocked)
            {
                return;
            }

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
            this.ResolveBus()?.Publish(new DoorOpeningSignal { Target = this });

            if (this.leafTransform == null)
            {
                Debug.LogError("[Door] leafTransform is not assigned.", this);
                this.currentState = DoorState.Closed;
                return;
            }

            this.StopActiveMotion();
            var version = this.motionVersion;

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

                if (this.isLocked || version != this.motionVersion)
                {
                    return;
                }
            }
            else
            {
                this.leafTransform.localPosition = this.openTransition.Destination;
            }

            this.currentState = DoorState.Open;
            this.Opened?.Invoke();
            this.ResolveBus()?.Publish(new DoorOpenedSignal { Target = this });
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
            this.ResolveBus()?.Publish(new DoorClosingSignal { Target = this });

            if (this.leafTransform == null)
            {
                Debug.LogError("[Door] leafTransform is not assigned.", this);
                this.currentState = DoorState.Closed;
                return;
            }

            this.StopActiveMotion();
            var version = this.motionVersion;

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

                if (version != this.motionVersion)
                {
                    return;
                }
            }
            else
            {
                this.leafTransform.localPosition = this.closeTransition.Destination;
            }

            this.currentState = DoorState.Closed;
            this.Closed?.Invoke();
            this.ResolveBus()?.Publish(new DoorClosedSignal { Target = this });
        }

        private ISignalBus ResolveBus()
        {
            return this.signalBus != null
                ? this.signalBus
                : SignalBusAccess.Current;
        }

        private void SyncLockBlocker()
        {
            var blocker = this.GetOrCreateLockBlocker();
            if (blocker != null)
            {
                blocker.enabled = this.isLocked;
            }
        }

        private BoxCollider GetOrCreateLockBlocker()
        {
            if (this.lockBlocker != null)
            {
                return this.lockBlocker;
            }

            var child = this.transform.Find(LockBlockerName);
            if (child == null)
            {
                child = new GameObject(LockBlockerName).transform;
                child.SetParent(this.transform, false);
            }

            this.lockBlocker = child.GetComponent<BoxCollider>();
            if (this.lockBlocker == null)
            {
                this.lockBlocker = child.gameObject.AddComponent<BoxCollider>();
            }

            this.lockBlocker.center = new Vector3(0f, 4f, 0f);
            this.lockBlocker.size = new Vector3(2f, 8f, 6f);
            this.lockBlocker.isTrigger = false;
            return this.lockBlocker;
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
            this.motionVersion++;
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
