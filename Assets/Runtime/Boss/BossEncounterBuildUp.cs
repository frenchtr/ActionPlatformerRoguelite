using System;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;
using UnityEngine.Playables;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boss
{
    /// <summary>
    /// Plays the boss build-up Timeline once when the encounter starts.
    /// The boss is invulnerable and combat stays off until the Timeline's completion
    /// signal (or the director reaching the end). The player is not input-locked.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossEncounterBuildUp : MonoBehaviour
    {
        [SerializeField]
        private PlayableDirector director;

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        private Action onCombatReady;
        private bool played;
        private bool completed;
        private bool holdingInvulnerability;
        private bool pendingHold;
        private bool startRequested;
        private bool subscribed;

        private void Awake()
        {
            this.Resolve();
            this.ConfigureDirector();
        }

        private void Start()
        {
            if (this.pendingHold)
            {
                this.HoldInvulnerability();
            }

            // Start runs after every OnEnable, including the SignalReceiver.
            // Playing from OnEnable can miss that receiver.
            this.TryStartDirector();
        }

        private void OnDestroy()
        {
            if (this.director != null && this.subscribed)
            {
                this.director.stopped -= this.OnDirectorStopped;
            }

            this.ReleaseInvulnerability();
        }

        /// <summary>
        /// Starts the build-up. <paramref name="onCombatReady"/> runs when it ends.
        /// A second call does nothing. A missing Timeline starts combat immediately.
        /// </summary>
        public void Play(Action onCombatReady)
        {
            if (this.played)
            {
                return;
            }

            this.played = true;
            this.onCombatReady = onCombatReady;
            this.Resolve();
            this.ConfigureDirector();

            if (this.director == null || this.director.playableAsset == null)
            {
                Debug.LogError(
                    "[BossEncounterBuildUp] No build-up Timeline assigned. Starting combat immediately.",
                    this);
                this.Finish();
                return;
            }

            this.HoldInvulnerability();
            this.startRequested = true;
            this.TryStartDirector();
        }

        private void TryStartDirector()
        {
            if (!this.startRequested || this.completed || this.director == null || this.director.playableAsset == null)
            {
                return;
            }

            if (!this.isActiveAndEnabled)
            {
                return;
            }

            this.HoldInvulnerability();
            this.startRequested = false;
            this.director.time = 0d;
            this.director.Play();
        }

        /// <summary>Timeline signal at the end of the build-up. Enables combat.</summary>
        public void CompleteBuildUp()
        {
            if (!this.played)
            {
                return;
            }

            this.Finish();
        }

        private void Resolve()
        {
            if (this.director == null)
            {
                this.director = this.GetComponent<PlayableDirector>();
            }

            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }

            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponentInParent<HealthBehaviour>();
            }
        }

        private void ConfigureDirector()
        {
            if (this.director == null)
            {
                return;
            }

            this.director.playOnAwake = false;
            this.director.timeUpdateMode = DirectorUpdateMode.GameTime;
            this.director.extrapolationMode = DirectorWrapMode.None;
            if (this.subscribed)
            {
                return;
            }

            this.director.stopped += this.OnDirectorStopped;
            this.subscribed = true;
        }

        private void OnDirectorStopped(PlayableDirector stoppedDirector)
        {
            if (!this.played || this.completed || stoppedDirector != this.director)
            {
                return;
            }

            var duration = stoppedDirector.duration;
            if (duration > 0d && stoppedDirector.time + 0.05d < duration)
            {
                return;
            }

            this.Finish();
        }

        private void HoldInvulnerability()
        {
            if (this.holdingInvulnerability || this.completed)
            {
                return;
            }

            var health = this.healthBehaviour != null ? this.healthBehaviour.Health : null;
            if (health == null)
            {
                this.pendingHold = true;
                return;
            }

            health.AddInvulnerabilitySource();
            this.holdingInvulnerability = true;
            this.pendingHold = false;
        }

        private void ReleaseInvulnerability()
        {
            this.pendingHold = false;
            if (!this.holdingInvulnerability)
            {
                return;
            }

            this.healthBehaviour.Health?.RemoveInvulnerabilitySource();
            this.holdingInvulnerability = false;
        }

        private void Finish()
        {
            if (this.completed)
            {
                return;
            }

            this.completed = true;
            this.ReleaseInvulnerability();
            var callback = this.onCombatReady;
            this.onCombatReady = null;
            callback?.Invoke();
        }
    }
}
