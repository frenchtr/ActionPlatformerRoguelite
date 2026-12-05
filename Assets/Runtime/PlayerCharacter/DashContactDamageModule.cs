using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// When enabled by a relic, dash passes through damageables and deals contact damage
    /// once per target per dash. Does not alter dash movement timing or invulnerability.
    /// </summary>
    public class DashContactDamageModule : CharacterModule, IDashContactDamage, IDamageSource
    {
        private static readonly Collider[] HitBuffer = new Collider[16];

        [SerializeField]
        private Vector3 hitboxSize = new(1.2f, 1.8f, 1f);

        [SerializeField]
        private Vector3 hitboxOffset = new(0f, 1f, 0f);

        [SerializeField]
        private LayerMask hitMask = ~0;

        [SerializeField]
        private bool drawHitboxGizmo = true;

        private DashModule dash;
        private CharacterMovementController movement;
        private IHasHealth selfHealth;
        private readonly HashSet<IHasHealth> hitThisDash = new();
        private bool wasDashing;
        private bool isEnabled;
        private float damage;
        private bool holdsPassThrough;

        // Run AfterUpdate before DashModule (Priority 0) ends the dash so the
        // final dash frame still applies contact hits and keeps pass-through.
        public override int Priority => -1;

        public bool IsEnabled => this.isEnabled;

        public float Damage => this.damage;

        private void Awake()
        {
            this.dash = this.GetComponent<DashModule>();
            this.movement = this.GetComponent<CharacterMovementController>();
            this.selfHealth = this.GetComponent<IHasHealth>()
                ?? this.GetComponentInChildren<IHasHealth>(true);
        }

        private void OnDisable()
        {
            this.ClearPassThrough();
            this.wasDashing = false;
        }

        public void Enable(float amount)
        {
            this.isEnabled = true;
            this.damage = Mathf.Max(0f, amount);
        }

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            if (!this.isEnabled || this.dash == null || this.dash.IsDashing)
            {
                return;
            }

            // Clear pass-through on the frame after dash ends so the final dash
            // motor step still ignores enemies.
            this.ClearPassThrough();
            this.wasDashing = false;
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
            if (this.dash == null)
            {
                return;
            }

            var isDashing = this.dash.IsDashing;
            if (isDashing && !this.wasDashing)
            {
                this.hitThisDash.Clear();
                if (this.isEnabled)
                {
                    this.BeginPassThrough();
                }
            }

            this.wasDashing = isDashing;

            if (!this.isEnabled || !isDashing || this.damage <= 0f)
            {
                return;
            }

            this.ApplyHits();
        }

        private void BeginPassThrough()
        {
            if (this.movement == null || this.holdsPassThrough)
            {
                return;
            }

            this.movement.IgnoreDamageableColliders = true;
            this.holdsPassThrough = true;
        }

        private void ClearPassThrough()
        {
            if (!this.holdsPassThrough || this.movement == null)
            {
                this.holdsPassThrough = false;
                return;
            }

            this.movement.IgnoreDamageableColliders = false;
            this.holdsPassThrough = false;
        }

        private void ApplyHits()
        {
            var center = this.transform.TransformPoint(this.hitboxOffset);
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
                    || target.Health == null
                    || target.Health.Current.Value <= 0f
                    || ReferenceEquals(target, this.selfHealth)
                    || !this.hitThisDash.Add(target))
                {
                    continue;
                }

                target.Health.TakeDamage(this, this.damage, null);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (!this.drawHitboxGizmo)
            {
                return;
            }

            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.3f);
            Gizmos.DrawCube(this.transform.TransformPoint(this.hitboxOffset), this.hitboxSize);
            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.9f);
            Gizmos.DrawWireCube(this.transform.TransformPoint(this.hitboxOffset), this.hitboxSize);
        }
    }
}
