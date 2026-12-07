using KinematicCharacterController;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.Signals;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Plays the defeat Timeline when this player dies. Banking and <see cref="Run.RunEndedSignal"/>
    /// stay on the death frame; the summary waits for <see cref="PlayerDefeatCompletedSignal"/>.
    /// A missing playable still publishes that signal so the summary cannot stick.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerDefeatSequence : MonoBehaviour
    {
        [SerializeField]
        private PlayableDirector director;

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private CinemachineImpulseSource impulseSource;

        [SerializeField]
        private Renderer bodyRenderer;

        [SerializeField]
        private Material deathFadeMaterial;

        [SerializeField]
        private Transform gfxRoot;

        [SerializeField]
        private KinematicCharacterMotor motor;

        [SerializeField]
        private Vector3 defeatImpulseVelocity = new(0.45f, -1.2f, 0f);

        private bool playing;
        private bool published;
        private bool hasCaptured;
        private bool motorFrozen;
        private Material originalMaterial;
        private Vector3 originalLocalPosition;
        private Quaternion originalLocalRotation;

        private ISignalBus Bus => this.signalBus;

        /// <summary>True while the defeat Timeline is playing.</summary>
        public bool IsPlaying => this.playing;

        private void Awake()
        {
            if (this.healthBehaviour == null)
            {
                this.healthBehaviour = this.GetComponent<HealthBehaviour>();
            }

            if (this.director == null)
            {
                this.director = this.GetComponent<PlayableDirector>();
            }

            if (this.impulseSource == null)
            {
                this.impulseSource = this.GetComponent<CinemachineImpulseSource>();
            }

            if (this.motor == null)
            {
                this.motor = this.GetComponent<KinematicCharacterMotor>();
            }

            if (this.gfxRoot == null)
            {
                this.gfxRoot = this.transform.Find("GFX");
            }

            if (this.bodyRenderer == null && this.gfxRoot != null)
            {
                this.bodyRenderer = this.gfxRoot.GetComponentInChildren<Renderer>(true);
            }

            if (this.director != null)
            {
                this.director.playOnAwake = false;
                this.director.stopped += this.OnDirectorStopped;
            }
        }

        private void OnEnable()
        {
            this.Bus?.Subscribe<DiedSignal>(this.OnDied);
            this.Bus?.Subscribe<HealthResetSignal>(this.OnHealthReset);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DiedSignal>(this.OnDied);
            this.Bus?.Unsubscribe<HealthResetSignal>(this.OnHealthReset);
        }

        private void OnDestroy()
        {
            if (this.director != null)
            {
                this.director.stopped -= this.OnDirectorStopped;
            }
        }

        /// <summary>Timeline signal at the hit. Larger than the chip-damage shake.</summary>
        public void PlayDefeatImpulse()
        {
            if (this.impulseSource == null)
            {
                return;
            }

            this.impulseSource.GenerateImpulseWithVelocity(this.defeatImpulseVelocity);
        }

        /// <summary>
        /// Timeline signal at the end of the shot. Hands off to the run summary.
        /// A later boss reaction can delay this publish.
        /// </summary>
        public void CompleteSequence()
        {
            this.PublishCompletion();
        }

        private void OnDied(DiedSignal signal)
        {
            if (this.playing || this.published || this.healthBehaviour == null)
            {
                return;
            }

            if (!ReferenceEquals(signal.Target, this.healthBehaviour))
            {
                return;
            }

            this.PlayTimeline();
        }

        private void OnHealthReset(HealthResetSignal signal)
        {
            if (this.healthBehaviour == null || !ReferenceEquals(signal.Target, this.healthBehaviour))
            {
                return;
            }

            if (!this.hasCaptured && !this.motorFrozen)
            {
                return;
            }

            var interrupted = this.playing && !this.published;
            this.StopDirector();
            this.RestoreBody();
            if (interrupted && !this.published)
            {
                this.PublishCompletion();
            }

            this.playing = false;
            this.published = false;
        }

        private void OnDirectorStopped(PlayableDirector stoppedDirector)
        {
            // Stop() destroys the graph before this runs, so time reads as the initial
            // time (0) even when the shot reached the end. A duration check would drop
            // that ending and leave the summary waiting. Health reset is the other
            // caller, and it also needs this publish when the shot was still playing.
            if (this.published || !this.playing || stoppedDirector == null)
            {
                return;
            }

            this.PublishCompletion();
        }

        private void PlayTimeline()
        {
            if (this.director == null || this.director.playableAsset == null)
            {
                Debug.LogError(
                    "[PlayerDefeatSequence] No defeat Timeline assigned. Showing the summary immediately.",
                    this);
                this.PublishCompletion();
                return;
            }

            this.CaptureRestPose();
            this.ApplyDeathFade();
            this.FreezeMotor();
            this.playing = true;
            this.director.time = 0d;
            this.director.Play();
        }

        private void PublishCompletion()
        {
            if (this.published)
            {
                return;
            }

            this.published = true;
            this.playing = false;
            this.Bus?.Publish(new PlayerDefeatCompletedSignal());
        }

        private void CaptureRestPose()
        {
            if (this.gfxRoot != null)
            {
                this.originalLocalPosition = this.gfxRoot.localPosition;
                this.originalLocalRotation = this.gfxRoot.localRotation;
            }

            if (this.bodyRenderer != null)
            {
                this.originalMaterial = this.bodyRenderer.sharedMaterial;
            }

            this.hasCaptured = true;
        }

        private void ApplyDeathFade()
        {
            if (this.bodyRenderer == null || this.deathFadeMaterial == null)
            {
                return;
            }

            this.bodyRenderer.sharedMaterial = this.deathFadeMaterial;
        }

        private void FreezeMotor()
        {
            if (this.motor == null || this.motorFrozen)
            {
                return;
            }

            this.motor.BaseVelocity = Vector3.zero;
            this.motor.enabled = false;
            this.motorFrozen = true;
        }

        private void RestoreBody()
        {
            if (this.bodyRenderer != null)
            {
                // The color track writes _BaseColor on material slot 0. The player lit
                // shader is opaque, so a leftover red block shows as a solid red capsule
                // after the shared material is restored. Clearing the unindexed block
                // does not clear that slot.
                ClearColorOverrides(this.bodyRenderer);
                if (this.originalMaterial != null)
                {
                    this.bodyRenderer.sharedMaterial = this.originalMaterial;
                }
            }

            if (this.gfxRoot != null && this.hasCaptured)
            {
                this.gfxRoot.localPosition = this.originalLocalPosition;
                this.gfxRoot.localRotation = this.originalLocalRotation;
            }

            if (this.motor != null && this.motorFrozen)
            {
                this.motor.BaseVelocity = Vector3.zero;
                this.motor.enabled = true;
            }

            this.hasCaptured = false;
            this.motorFrozen = false;
            this.originalMaterial = null;
        }

        private static void ClearColorOverrides(Renderer renderer)
        {
            renderer.SetPropertyBlock(null);
            var materialCount = renderer.sharedMaterials != null ? renderer.sharedMaterials.Length : 0;
            var slots = Mathf.Max(1, materialCount);
            for (var i = 0; i < slots; i++)
            {
                renderer.SetPropertyBlock(null, i);
            }
        }

        private void StopDirector()
        {
            if (this.director == null || this.director.state != PlayState.Playing)
            {
                return;
            }

            this.director.Stop();
        }
    }
}
