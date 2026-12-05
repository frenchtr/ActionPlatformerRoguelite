using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.AI;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Audio;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.MeleeDefense;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Face-aimed primary strike: press Attack for one swing toward <see cref="CharacterSimulationContext.FacingSign"/>.
    /// Edge-triggered only — hold does not autofire. Hits each <see cref="IHasHealth"/> at most once per swing.
    /// Attack in a parry window deflects; Attack during post-deflect vulnerability is a riposte (APR-135 / APR-146).
    /// </summary>
    public class AttackModule : CharacterModule, IDamageSource, IWeaponLoadout
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        [SerializeField]
        private float damage = 20f;

        [SerializeField]
        private float activeDuration = 0.08f;

        [SerializeField]
        private float recoveryDuration = 0.27f;

        [SerializeField]
        private Vector3 hitboxSize = new(1.2f, 1.4f, 1f);

        [SerializeField]
        private float hitboxForwardOffset = 0.9f;

        [SerializeField]
        private float hitboxHeightOffset = 1f;

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private bool drawHitboxGizmo = true;

        [SerializeField]
        private AttackSwipeFeedback swipeFeedback;

        [SerializeField]
        private ScriptableAudioService audioService;

        [SerializeField]
        private SoundCue swingCue;

        [SerializeField]
        private SoundCue dashSwingCue;

        [Header("Parry / Riposte")]
        [Tooltip("Max distance from the player used when resolving a parry against active telegraphs.")]
        [SerializeField]
        private float parryRange = 2.5f;

        [Tooltip("Damage multiplier applied when Attack hits an enemy during its post-deflect vulnerability.")]
        [SerializeField]
        private float riposteDamageMultiplier = RiposteDamage.DefaultMultiplier;

        private Stat damageStat;
        private bool isEvolved;
        private DashModule dashModule;

        public override int Priority => 30;

        public bool IsAttacking { get; private set; }

        public IStat Damage => this.damageStat;

        public bool IsEvolved => this.isEvolved;

        public float RiposteDamageMultiplier => this.riposteDamageMultiplier;

        public float ParryRange => this.parryRange;

        private readonly HashSet<IHasHealth> hitThisSwing = new();
        private float activeRemaining;
        private float recoveryRemaining;
        private int swingFacingSign = 1;
        private IHasHealth selfHealth;
        private bool spentAsParry;

        private void Awake()
        {
            this.selfHealth = this.GetComponent<IHasHealth>();
            this.dashModule = this.GetComponent<DashModule>();
            this.damageStat = new Stat
            {
                Base = this.damage,
            };
        }

        public void AddDamageBonus(float amount)
        {
            if (this.damageStat == null || amount <= 0f)
            {
                return;
            }

            this.damageStat.Base += amount;
        }

        public void Evolve(float damageBonus)
        {
            if (this.isEvolved)
            {
                return;
            }

            this.isEvolved = true;
            this.AddDamageBonus(Mathf.Max(0f, damageBonus));
        }

        public void Reset()
        {
            this.isEvolved = false;
            if (this.damageStat == null)
            {
                this.damageStat = new Stat
                {
                    Base = this.damage,
                };
                return;
            }

            this.damageStat.Base = this.damage;
        }

        /// <summary>
        /// World-space center of the primary attack AABB for the given facing.
        /// </summary>
        public static Vector3 GetHitboxWorldCenter(
            Vector3 rootPosition,
            float facingSign,
            float heightOffset,
            float forwardOffset)
        {
            var facing = facingSign < 0f ? -1f : 1f;
            return rootPosition
                + (Vector3.up * heightOffset)
                + (Vector3.right * facing * forwardOffset);
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            if (this.recoveryRemaining > 0f)
            {
                this.recoveryRemaining = Mathf.Max(0f, this.recoveryRemaining - context.DeltaTime);
            }

            if (!this.IsAttacking
                && context.Command.AttackDown
                && this.recoveryRemaining <= 0f)
            {
                this.BeginSwing(context);
            }

            if (!this.IsAttacking)
            {
                return;
            }

            context.LockFacing = true;
            context.FacingSign = this.swingFacingSign;
            this.ApplyHits();
            this.ShowSwipeFeedback();
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
            if (!this.IsAttacking)
            {
                return;
            }

            this.activeRemaining -= context.DeltaTime;
            if (this.activeRemaining > 0f)
            {
                return;
            }

            this.IsAttacking = false;
            this.spentAsParry = false;
            this.hitThisSwing.Clear();
            this.recoveryRemaining = this.recoveryDuration;
            this.swipeFeedback?.Hide();
        }

        private void BeginSwing(CharacterSimulationContext context)
        {
            this.swingFacingSign = context.FacingSign < 0 ? -1 : 1;
            this.IsAttacking = true;
            this.activeRemaining = this.activeDuration;
            this.hitThisSwing.Clear();
            this.spentAsParry = this.TryParryActiveAttacks();
            this.ShowSwipeFeedback();

            var cue = this.dashModule != null && this.dashModule.IsDashing
                ? this.dashSwingCue != null ? this.dashSwingCue : this.swingCue
                : this.swingCue;
            this.audioService?.Play(cue);
        }

        private bool TryParryActiveAttacks()
        {
            if (!ParryAttempt.TryDeflectNearest(
                    this.transform.position,
                    this.swingFacingSign,
                    this.parryRange,
                    AICombatBehaviourBase.ActiveParryableAttacks,
                    this,
                    out var deflected))
            {
                return false;
            }

            // AttackDeflectedSignal arms listeners that were already subscribed. If the enemy
            // prefab was not re-wired yet, ensure a riposte receiver exists and arm it now.
            if (deflected is Component source)
            {
                var riposte = source.GetComponentInParent<RiposteVulnerabilityBehaviour>();
                if (riposte == null)
                {
                    riposte = source.gameObject.AddComponent<RiposteVulnerabilityBehaviour>();
                    riposte.ArmRiposteVulnerability(riposte.VulnerabilityDuration);
                }
                else if (!riposte.IsRiposteVulnerable)
                {
                    riposte.ArmRiposteVulnerability(riposte.VulnerabilityDuration);
                }
            }

            return true;
        }

        private void ShowSwipeFeedback()
        {
            if (this.swipeFeedback == null)
            {
                return;
            }

            var center = GetHitboxWorldCenter(
                this.transform.position,
                this.swingFacingSign,
                this.hitboxHeightOffset,
                this.hitboxForwardOffset);
            this.swipeFeedback.Show(center, this.hitboxSize);
        }

        private void ApplyHits()
        {
            // Parry Attack is spent on deflect; the follow-up Attack is the riposte punish.
            if (this.spentAsParry)
            {
                return;
            }

            var center = GetHitboxWorldCenter(
                this.transform.position,
                this.swingFacingSign,
                this.hitboxHeightOffset,
                this.hitboxForwardOffset);
            var halfExtents = this.hitboxSize * 0.5f;
            var hitCount = Physics.OverlapBoxNonAlloc(
                center,
                halfExtents,
                HitBuffer,
                Quaternion.identity,
                this.hitMask,
                QueryTriggerInteraction.Ignore);

            for (var i = 0; i < hitCount; i++)
            {
                var hit = HitBuffer[i];
                if (hit == null)
                {
                    continue;
                }

                var target = hit.GetComponentInParent<IHasHealth>();
                if (target == null
                    || ReferenceEquals(target, this.selfHealth)
                    || !this.hitThisSwing.Add(target))
                {
                    continue;
                }

                var riposteTarget = hit.GetComponentInParent<IRiposteVulnerable>();
                var amount = RiposteDamage.Resolve(
                    this.damageStat.Value,
                    this.riposteDamageMultiplier,
                    riposteTarget,
                    out _);
                target.Health.TakeDamage(this, amount, null);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!this.drawHitboxGizmo)
            {
                return;
            }

            var facing = 1f;
            foreach (Transform child in this.transform)
            {
                if (child.name != "GFX")
                {
                    continue;
                }

                facing = child.localScale.x < 0f ? -1f : 1f;
                break;
            }

            var center = GetHitboxWorldCenter(
                this.transform.position,
                facing,
                this.hitboxHeightOffset,
                this.hitboxForwardOffset);

            Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.35f);
            Gizmos.DrawCube(center, this.hitboxSize);
            Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.9f);
            Gizmos.DrawWireCube(center, this.hitboxSize);
        }
    }
}
