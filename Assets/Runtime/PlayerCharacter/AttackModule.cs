using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Face-aimed primary strike: press Attack for one swing toward <see cref="CharacterSimulationContext.FacingSign"/>.
    /// Edge-triggered only — hold does not autofire. Hits each <see cref="IHasHealth"/> at most once per swing.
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

        private Stat damageStat;
        private bool isEvolved;

        public override int Priority => 30;

        public bool IsAttacking { get; private set; }

        public IStat Damage => this.damageStat;

        public bool IsEvolved => this.isEvolved;

        private readonly HashSet<IHasHealth> hitThisSwing = new();
        private float activeRemaining;
        private float recoveryRemaining;
        private int swingFacingSign = 1;
        private IHasHealth selfHealth;

        private void Awake()
        {
            this.selfHealth = this.GetComponent<IHasHealth>();
            this.damageStat = new Stat
            {
                Base = this.damage,
            };
        }

        public void Evolve(float damageBonus)
        {
            if (this.isEvolved)
            {
                return;
            }

            this.isEvolved = true;
            if (this.damageStat != null)
            {
                this.damageStat.Base += Mathf.Max(0f, damageBonus);
            }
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
            this.hitThisSwing.Clear();
            this.recoveryRemaining = this.recoveryDuration;
        }

        private void BeginSwing(CharacterSimulationContext context)
        {
            this.swingFacingSign = context.FacingSign < 0 ? -1 : 1;
            this.IsAttacking = true;
            this.activeRemaining = this.activeDuration;
            this.hitThisSwing.Clear();
        }

        private void ApplyHits()
        {
            var facing = this.swingFacingSign < 0 ? -1f : 1f;
            var center = this.transform.position
                + (Vector3.up * this.hitboxHeightOffset)
                + (Vector3.right * facing * this.hitboxForwardOffset);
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

                target.Health.TakeDamage(this, this.damageStat.Value, null);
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

            var center = this.transform.position
                + (Vector3.up * this.hitboxHeightOffset)
                + (Vector3.right * facing * this.hitboxForwardOffset);

            Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.35f);
            Gizmos.DrawCube(center, this.hitboxSize);
            Gizmos.color = new Color(1f, 0.35f, 0.15f, 0.9f);
            Gizmos.DrawWireCube(center, this.hitboxSize);
        }
    }
}
