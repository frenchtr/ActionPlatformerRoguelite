using System;
using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat.MeleeDefense;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    /// <summary>
    /// Parry on Attack during a telegraphed enemy pre-impact window.
    /// Success = deflect (cancel attack, no damage). Consumes the Attack press without a swing
    /// and without requiring the parry tap to deal damage to the enemy.
    /// Miss / early Attack falls through to <see cref="WeaponModule"/> (normal recovery).
    /// No stamina. Does not implement riposte (APR-146) — raises <see cref="Deflected"/> after
    /// the attack publishes <see cref="AttackDeflectedSignal"/>.
    /// </summary>
    public class ParryModule : CharacterModule, IParryTuning
    {
        private static readonly Collider[] OverlapBuffer = new Collider[24];
        private static readonly List<IParryableAttack> CandidateBuffer = new(16);

        [SerializeField]
        [Tooltip("Max distance from the player to consider a parryable telegraph.")]
        private float parryRange = 3.25f;

        [SerializeField]
        private LayerMask parryMask = ~0;

        [SerializeField]
        private DefenseSuccessFlash successFlash;

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue parryCue;

        private bool parryBaselineCaptured;
        private float baselineParryRange;

        /// <summary>
        /// Raised after a successful deflect. APR-146 should arm riposte vulnerability from this
        /// (the signal bus also receives <see cref="AttackDeflectedSignal"/> from the enemy verb).
        /// </summary>
        public event Action<AttackDeflectedSignal> Deflected;

        public override int Priority => 25;

        /// <summary>
        /// True if the most recent update consumed Attack as a deflect.
        /// </summary>
        public bool DidDeflectThisFrame { get; private set; }

        /// <summary>
        /// Last successful deflect payload. Null when no deflect this frame.
        /// </summary>
        public AttackDeflectedSignal? LastDeflect { get; private set; }

        public float ParryRange
        {
            get => this.parryRange;
            set => this.parryRange = Mathf.Max(0f, value);
        }

        public void SetBaseline(float parryRange)
        {
            this.parryRange = Mathf.Max(0f, parryRange);
            this.baselineParryRange = this.parryRange;
            this.parryBaselineCaptured = true;
        }

        public void ResetTuning()
        {
            this.CaptureParryBaseline();
            if (!this.parryBaselineCaptured)
            {
                return;
            }

            this.parryRange = this.baselineParryRange;
        }

        private void Awake()
        {
            if (this.successFlash == null)
            {
                this.successFlash = this.GetComponent<DefenseSuccessFlash>()
                    ?? this.GetComponentInChildren<DefenseSuccessFlash>(true);
            }

            this.CaptureParryBaseline();
        }

        private void CaptureParryBaseline()
        {
            if (this.parryBaselineCaptured)
            {
                return;
            }

            this.baselineParryRange = this.parryRange;
            this.parryBaselineCaptured = true;
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            this.DidDeflectThisFrame = false;
            this.LastDeflect = null;

            if (!context.Command.AttackDown || context.SuppressAttack || this.BowOwnsAttack())
            {
                return;
            }

            var rules = this.GetComponent<BoonRulesBehaviour>();
            if (rules != null && rules.IsLocked(VerbLock.Parry))
            {
                return;
            }

            this.CollectNearbyCandidates();
            this.TryParryCandidates(context, CandidateBuffer);
        }

        /// <summary>
        /// Test seam: attempt a deflect against an explicit candidate list (no physics).
        /// </summary>
        public bool TryParryCandidates(
            CharacterSimulationContext context,
            IReadOnlyList<IParryableAttack> candidates)
        {
            if (!context.Command.AttackDown || context.SuppressAttack || this.BowOwnsAttack())
            {
                return false;
            }

            if (!ParryAttempt.TryDeflectNearest(
                    this.transform.position,
                    context.FacingSign,
                    this.parryRange,
                    candidates,
                    this,
                    out var deflected))
            {
                return false;
            }

            var signal = new AttackDeflectedSignal
            {
                Parrier = this,
                AttackSource = deflected as Component,
                MoveId = deflected.MoveId,
                WorldPosition = deflected.WorldPosition,
            };

            this.DidDeflectThisFrame = true;
            this.LastDeflect = signal;
            context.SuppressAttack = true;
            context.RequestWeaponCastCancel(WeaponCastCancel.All);

            var command = context.Command;
            command.AttackDown = false;
            context.Command = command;

            this.PlayParrySuccess(signal.WorldPosition);

            // Ensure riposte can arm even if the enemy prefab was not re-wired yet.
            // TryDeflect already published AttackDeflectedSignal; arm locally if needed.
            this.EnsureRiposteArmed(deflected as Component);

            this.Deflected?.Invoke(signal);
            return true;
        }

        private bool BowOwnsAttack()
        {
            var weapon = this.GetComponent<WeaponModule>();
            return weapon != null && weapon.UsesBow;
        }

        private void PlayParrySuccess(Vector3 worldPosition)
        {
            this.audioService?.Play(this.parryCue);
            this.successFlash?.PlayParry(worldPosition + Vector3.up * 0.5f);
        }

        private void EnsureRiposteArmed(Component attackSource)
        {
            if (attackSource == null)
            {
                return;
            }

            var riposte = attackSource.GetComponentInParent<RiposteVulnerabilityBehaviour>();
            if (riposte == null)
            {
                riposte = attackSource.gameObject.AddComponent<RiposteVulnerabilityBehaviour>();
                riposte.ArmRiposteVulnerability(riposte.VulnerabilityDuration);
                return;
            }

            if (!riposte.IsRiposteVulnerable)
            {
                riposte.ArmRiposteVulnerability(riposte.VulnerabilityDuration);
            }
        }

        private void CollectNearbyCandidates()
        {
            CandidateBuffer.Clear();
            var hitCount = Physics.OverlapSphereNonAlloc(
                this.transform.position,
                this.parryRange,
                OverlapBuffer,
                this.parryMask,
                QueryTriggerInteraction.Collide);

            for (var i = 0; i < hitCount; i++)
            {
                var hit = OverlapBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                var behaviours = hit.GetComponentsInParent<MonoBehaviour>();
                for (var b = 0; b < behaviours.Length; b++)
                {
                    if (behaviours[b] is IParryableAttack attack
                        && !CandidateBuffer.Contains(attack))
                    {
                        CandidateBuffer.Add(attack);
                    }
                }
            }
        }
    }
}
