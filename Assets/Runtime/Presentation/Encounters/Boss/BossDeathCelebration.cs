using System.Collections;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Core.Signals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Content.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters;
using TravisRFrench.ActionPlatformerRoguelite.Application.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs.StartingWeapons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.StartingWeapons;
using TravisRFrench.Signals;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using TravisRFrench.ActionPlatformerRoguelite.Application.Encounters.Boss;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters.Boss;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Encounters.Boss
{
    /// <summary>
    /// Plays the boss-death Timeline when this boss dies and holds the corpse until the
    /// Timeline's completion signal fires. The body switches to a transparent material
    /// so the Timeline can turn it red and fade it out while it shakes and sinks through
    /// the floor. Signal reactions on this component drive impulse, stingers, and the
    /// handoff into <see cref="BossClearFlow"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossDeathCelebration : MonoBehaviour
    {
        [SerializeField]
        private PlayableDirector director;

        [SerializeField]
        private EnemyDeath enemyDeath;

        [SerializeField]
        private HealthBehaviour healthBehaviour;

        [SerializeField]
        private ScriptableSignalBus signalBus;

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private CinemachineImpulseSource impulseSource;

        [SerializeField]
        private SoundCue killingBlowCue;

        [SerializeField]
        private SoundCue bodyFallCue;

        [SerializeField]
        private SoundCue deathStingCue;

        [SerializeField]
        private Renderer bodyRenderer;

        [SerializeField]
        private Material deathFadeMaterial;

        [SerializeField]
        private Vector3 killingBlowVelocity = new(0.35f, 1.15f, 0f);

        [SerializeField]
        private Vector3 bodyFallVelocity = new(0.05f, -0.55f, 0f);

        private string roomId = BossClearFlow.DefaultRoomId;
        private bool playing;
        private bool cancelled;
        private bool published;
        private Coroutine finishRoutine;

        private ISignalBus Bus => this.signalBus;

        private void Awake()
        {
            if (this.enemyDeath == null)
            {
                this.enemyDeath = this.GetComponent<EnemyDeath>();
            }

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

            this.enemyDeath?.HoldDespawn();

            var room = EncounterRoomResolver.Resolve(this);
            if (room != null && !string.IsNullOrEmpty(room.RoomId))
            {
                this.roomId = room.RoomId;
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
            this.Bus?.Subscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.Bus?.Subscribe<RunEndedSignal>(this.OnRunEnded);
        }

        private void OnDisable()
        {
            this.Bus?.Unsubscribe<DiedSignal>(this.OnDied);
            this.Bus?.Unsubscribe<RoomClearedSignal>(this.OnRoomCleared);
            this.Bus?.Unsubscribe<RunEndedSignal>(this.OnRunEnded);
        }

        private void OnDestroy()
        {
            if (this.director != null)
            {
                this.director.stopped -= this.OnDirectorStopped;
            }
        }

        /// <summary>Timeline signal: the killing blow. Heavy impulse plus the impact cue.</summary>
        public void PlayKillingBlow()
        {
            this.GenerateImpulse(this.killingBlowVelocity);
            this.audioService?.Play(this.killingBlowCue);
        }

        /// <summary>Timeline signal: the body lands. A smaller downward impulse plus an impact cue.</summary>
        public void PlayBodyFall()
        {
            this.GenerateImpulse(this.bodyFallVelocity);
            this.audioService?.Play(this.bodyFallCue);
        }

        /// <summary>Timeline signal: the death stinger on the stinger bus.</summary>
        public void PlayDeathSting()
        {
            this.audioService?.Play(this.deathStingCue);
        }

        /// <summary>
        /// Timeline signal at the end of the shot. Despawns after the next physics step,
        /// then publishes <see cref="BossDeathCelebratedSignal"/>.
        /// </summary>
        public void CompleteCelebration()
        {
            if (this.cancelled || this.published || this.finishRoutine != null)
            {
                return;
            }

            this.playing = false;
            this.finishRoutine = this.StartCoroutine(this.FinishAfterPhysics());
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

        private void OnRoomCleared(RoomClearedSignal signal)
        {
            if (!string.Equals(signal.RoomId, this.roomId, System.StringComparison.Ordinal))
            {
                return;
            }

            if (this.playing || this.published || this.finishRoutine != null)
            {
                return;
            }

            var dead = this.healthBehaviour != null
                && this.healthBehaviour.Health != null
                && this.healthBehaviour.Health.IsDead;
            if (dead)
            {
                return;
            }

            // A boss-room clear while the boss is still alive (debug clear) must not
            // wait forever for a Timeline that will not play.
            this.CompleteCelebration();
        }

        private void OnRunEnded(RunEndedSignal signal)
        {
            this.Cancel();
        }

        private void OnDirectorStopped(PlayableDirector stoppedDirector)
        {
            if (this.cancelled || this.published || this.finishRoutine != null)
            {
                return;
            }

            if (stoppedDirector == null)
            {
                return;
            }

            var duration = stoppedDirector.duration;
            if (duration > 0d && stoppedDirector.time + 0.05d < duration)
            {
                return;
            }

            this.CompleteCelebration();
        }

        private void PlayTimeline()
        {
            if (this.director == null || this.director.playableAsset == null)
            {
                Debug.LogError("[BossDeathCelebration] No death Timeline assigned. Ending the beat immediately.", this);
                this.CompleteCelebration();
                return;
            }

            this.ApplyDeathFade();
            this.BindCinemachineBrain();
            this.playing = true;
            this.director.time = 0d;
            this.director.Play();
        }

        private void ApplyDeathFade()
        {
            if (this.bodyRenderer == null)
            {
                var gfx = this.transform.Find("GFX");
                if (gfx != null)
                {
                    this.bodyRenderer = gfx.GetComponent<Renderer>();
                }
            }

            if (this.bodyRenderer == null)
            {
                return;
            }

            if (this.deathFadeMaterial == null)
            {
                Debug.LogWarning(
                    "[BossDeathCelebration] No death fade material. Opaque Lit ignores alpha, so the body will tint and not fade.",
                    this);
                return;
            }

            this.bodyRenderer.sharedMaterial = this.deathFadeMaterial;
        }

        private void BindCinemachineBrain()
        {
            if (this.director.playableAsset is not TimelineAsset timeline)
            {
                return;
            }

            var brain = Object.FindFirstObjectByType<CinemachineBrain>();
            if (brain == null)
            {
                return;
            }

            foreach (var track in timeline.GetOutputTracks())
            {
                if (track is CinemachineTrack)
                {
                    this.director.SetGenericBinding(track, brain);
                }
            }
        }

        private void Cancel()
        {
            if (this.published || this.cancelled)
            {
                return;
            }

            this.cancelled = true;
            this.playing = false;
            if (this.finishRoutine != null)
            {
                this.StopCoroutine(this.finishRoutine);
                this.finishRoutine = null;
            }

            if (this.director != null && this.director.state == PlayState.Playing)
            {
                this.director.Stop();
            }

            this.enemyDeath?.ReleaseDespawn();
        }

        private IEnumerator FinishAfterPhysics()
        {
            yield return new WaitForFixedUpdate();
            this.finishRoutine = null;
            if (this.cancelled || this.published)
            {
                yield break;
            }

            this.published = true;
            this.enemyDeath?.ReleaseDespawn();
            this.Bus?.Publish(new BossDeathCelebratedSignal());
        }

        private void GenerateImpulse(Vector3 velocity)
        {
            if (this.impulseSource == null)
            {
                return;
            }

            this.impulseSource.GenerateImpulseWithVelocity(velocity);
        }
    }
}
