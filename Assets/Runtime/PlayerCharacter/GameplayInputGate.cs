using System;
using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    [CreateAssetMenu(
        fileName = "Gameplay Input Gate",
        menuName = "Action Platformer/Player/Gameplay Input Gate")]
    public sealed class GameplayInputGate : ScriptableObject, IGameplayInputGate
    {
        public const int DefaultUiReleaseHoldFrames = 3;

        private readonly HashSet<string> reasons = new(StringComparer.Ordinal);

        private string deferredPopReason;
        private int deferredPopFrames;

        public bool IsLocked => this.reasons.Count > 0 || this.deferredPopFrames > 0;

        public event Action<bool> LockChanged;

        /// <summary>
        /// Drops lock state left on loaded gate assets when domain reload is disabled.
        /// Runs before scene <c>OnEnable</c>, so the next session does not inherit a UI lock
        /// from a Play Mode exit while a screen was open. Does not notify
        /// <see cref="LockChanged"/>: nothing from the new session is subscribed yet.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAllGatesOnSubsystemRegistration()
        {
            var gates = Resources.FindObjectsOfTypeAll<GameplayInputGate>();
            for (var i = 0; i < gates.Length; i++)
            {
                gates[i].ResetRuntimeState();
            }
        }

        /// <summary>
        /// Clears reasons and any deferred UI unlock without notifying listeners.
        /// </summary>
        internal void ResetRuntimeState()
        {
            this.CancelDeferredPop();
            this.reasons.Clear();
            this.LockChanged = null;
        }

        public void PushLock(string reason)
        {
            if (string.IsNullOrEmpty(reason))
            {
                throw new ArgumentException("Lock reason is required.", nameof(reason));
            }

            this.CancelDeferredPop();

            var wasLocked = this.IsLocked;
            this.reasons.Add(reason);
            if (!wasLocked && this.IsLocked)
            {
                this.LockChanged?.Invoke(true);
            }
        }

        public void PopLock(string reason)
        {
            if (string.IsNullOrEmpty(reason))
            {
                throw new ArgumentException("Lock reason is required.", nameof(reason));
            }

            if (!this.reasons.Contains(reason))
            {
                return;
            }

            // Hold gameplay locked a few frames after UI closes so Cancel/East cannot
            // bleed into Player Interact/Dash/Jump on the same press.
            // Reason string matches UIController.UiInputLockReason ("ui").
            if (reason == "ui"
                && this.reasons.Count == 1
                && this.deferredPopFrames <= 0)
            {
                this.deferredPopReason = reason;
                this.deferredPopFrames = DefaultUiReleaseHoldFrames;
                return;
            }

            this.PopLockImmediate(reason);
        }

        /// <summary>
        /// Advances deferred UI unlock. Call once per frame from gameplay input.
        /// </summary>
        public void Tick()
        {
            if (this.deferredPopFrames <= 0)
            {
                return;
            }

            this.deferredPopFrames--;
            if (this.deferredPopFrames > 0)
            {
                return;
            }

            var reason = this.deferredPopReason;
            this.deferredPopReason = null;
            if (!string.IsNullOrEmpty(reason))
            {
                this.PopLockImmediate(reason);
            }
        }

        public void Clear()
        {
            this.CancelDeferredPop();

            if (this.reasons.Count == 0)
            {
                return;
            }

            this.reasons.Clear();
            this.LockChanged?.Invoke(false);
        }

        private void PopLockImmediate(string reason)
        {
            var wasLocked = this.IsLocked;
            this.reasons.Remove(reason);
            if (wasLocked && !this.IsLocked)
            {
                this.LockChanged?.Invoke(false);
            }
        }

        private void CancelDeferredPop()
        {
            this.deferredPopReason = null;
            this.deferredPopFrames = 0;
        }
    }
}
