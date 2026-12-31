using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Players;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss
{
    /// <summary>
    /// Plays the boss build-up Timeline once when the encounter starts.
    /// A high-priority camera looks at the boss and player input stays locked until the
    /// Timeline ends. The boss is invulnerable and combat stays off until then.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossEncounterBuildUp : MonoBehaviour
    {
        public const string InputLockReason = "boss-build-up";

        [SerializeField]
        private PlayableDirector director;

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private GameplayInputGate inputGate;

        [SerializeField]
        private GameObject lookCamera;

        private Action onCombatReady;
        private bool played;
        private bool completed;
        private bool holdingInvulnerability;
        private bool pendingHold;
        private bool startRequested;
        private bool playbackStarted;
        private bool subscribed;
        private bool inputLocked;
        private bool capturedPose;
        private Vector3 bodyLocalPosition;
        private Quaternion bodyLocalRotation;
        private float elapsed;

        private void Awake()
        {
            this.Resolve();
            this.ConfigureDirector();

            // The activator can start the encounter from an earlier Awake. Do not
            // hide a camera that Play() already turned on.
            if (!this.played)
            {
                this.HideLookCamera();
            }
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

        private void Update()
        {
            if (!this.playbackStarted || this.completed)
            {
                return;
            }

            this.elapsed += UnityEngine.Time.deltaTime;
            var duration = this.AssetDuration();
            if (duration <= 0d)
            {
                return;
            }

            var directorAtEnd = this.director != null
                && this.director.time > 0d
                && this.director.time + 0.02d >= duration;
            if (directorAtEnd || this.elapsed >= duration)
            {
                this.Finish();
            }
        }

        private void OnDestroy()
        {
            if (this.director != null && this.subscribed)
            {
                this.director.stopped -= this.OnDirectorStopped;
            }

            this.ReleaseInvulnerability();
            this.HideLookCamera();
            this.UnlockInput();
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

            this.CapturePose();
            this.HoldInvulnerability();
            this.LockInput();
            this.ShowLookCamera();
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
            this.playbackStarted = true;
            this.elapsed = 0f;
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
            if (!this.playbackStarted || this.completed || stoppedDirector != this.director)
            {
                return;
            }

            var duration = this.AssetDuration();
            if (duration <= 0d)
            {
                return;
            }

            // Stop() resets director.time, so a natural end can report time 0.
            // Elapsed play time is the backup the signal and the clock both cover.
            var timeAtEnd = stoppedDirector.time + 0.05d >= duration;
            var watchedTheBeat = this.elapsed + 0.05f >= (float)duration;
            if (!timeAtEnd && !watchedTheBeat)
            {
                return;
            }

            this.Finish();
        }

        private double AssetDuration()
        {
            if (this.director?.playableAsset is TimelineAsset timeline
                && timeline.duration > 0d
                && !double.IsInfinity(timeline.duration))
            {
                return timeline.duration;
            }

            var duration = this.director != null ? this.director.duration : 0d;
            if (double.IsNaN(duration) || double.IsInfinity(duration) || duration < 0d)
            {
                return 0d;
            }

            return duration;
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

        private void LockInput()
        {
            if (this.inputLocked || this.inputGate == null)
            {
                return;
            }

            this.inputGate.PushLock(InputLockReason);
            this.inputLocked = true;
        }

        private void UnlockInput()
        {
            if (!this.inputLocked)
            {
                return;
            }

            this.inputGate?.PopLock(InputLockReason);
            this.inputLocked = false;
        }

        private void ShowLookCamera()
        {
            if (this.lookCamera != null)
            {
                this.lookCamera.SetActive(true);
            }
        }

        private void HideLookCamera()
        {
            if (this.lookCamera != null)
            {
                this.lookCamera.SetActive(false);
            }
        }

        private Transform Body()
        {
            var root = this.transform.parent != null ? this.transform.parent : this.transform;
            return root.Find("GFX");
        }

        private void CapturePose()
        {
            var body = this.Body();
            if (body == null)
            {
                return;
            }

            this.bodyLocalPosition = body.localPosition;
            this.bodyLocalRotation = body.localRotation;
            this.capturedPose = true;
        }

        private void RestoreBody()
        {
            var body = this.Body();
            if (body == null)
            {
                return;
            }

            if (this.capturedPose)
            {
                body.localPosition = this.bodyLocalPosition;
                body.localRotation = this.bodyLocalRotation;
            }

            var renderer = body.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.SetPropertyBlock(null);
            }
        }

        private void Finish()
        {
            if (this.completed)
            {
                return;
            }

            this.completed = true;
            this.ReleaseInvulnerability();
            if (this.director != null && this.director.state == PlayState.Playing)
            {
                this.director.Stop();
            }

            this.RestoreBody();
            this.HideLookCamera();
            this.UnlockInput();
            var callback = this.onCombatReady;
            this.onCombatReady = null;
            callback?.Invoke();
        }
    }
}
