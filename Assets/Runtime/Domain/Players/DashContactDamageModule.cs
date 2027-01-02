using System.Collections.Generic;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Boons;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Combat;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Players
{
    /// <summary>
    /// When enabled by a relic, deals contact damage once per target per dash.
    /// Pass-through and exit clearance are baseline <see cref="DashModule"/> behavior.
    /// </summary>
    public class DashContactDamageModule : CharacterModule, IDashContactDamage, IDamageSource, IEffectSource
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

        [SerializeField]
        [Tooltip("Damage type asset. Empty uses DamageType.None.")]
        private DamageType damageType;

        private DashModule dash;
        private IHasHealth selfHealth;
        private readonly HashSet<IHasHealth> hitThisDash = new();
        private bool wasDashing;
        private int seenDashSerial;
        private bool isEnabled;
        private float damage;

        // Run AfterUpdate before DashModule (Priority 0) ends the dash so the
        // final dash frame still applies contact hits.
        public override int Priority => -1;

        public bool IsEnabled => this.isEnabled;

        public float Damage => this.damage;

        public IDamageType Type
        {
            get => this.damageType != null ? this.damageType : DamageType.None;
            set => this.damageType = value as DamageType;
        }

        private void Awake()
        {
            this.dash = this.GetComponent<DashModule>();
            this.selfHealth = this.GetComponent<IHasHealth>()
                ?? this.GetComponentInChildren<IHasHealth>(true);
        }

        public void Enable(float amount)
        {
            this.isEnabled = true;
            this.damage = Mathf.Max(0f, amount);
        }

        public void AddDamage(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            if (!this.isEnabled)
            {
                return;
            }

            this.damage += amount;
        }

        public void Disable()
        {
            this.isEnabled = false;
            this.damage = 0f;
        }

        public override void AfterUpdate(CharacterSimulationContext context)
        {
            if (this.dash == null)
            {
                return;
            }

            var isDashing = this.dash.IsDashing;
            if (isDashing && (!this.wasDashing || this.dash.DashSerial != this.seenDashSerial))
            {
                this.hitThisDash.Clear();
                this.seenDashSerial = this.dash.DashSerial;
            }

            this.wasDashing = isDashing;

            var rules = this.GetComponent<BoonRulesBehaviour>();
            var bonus = rules != null ? rules.DashContactBonus : 0f;
            var relay = this.GetComponent<IFixedDamageRelicRelay>();
            if (!isDashing || (rules != null && rules.SuppressDashDamage))
            {
                return;
            }

            if (relay != null && relay.HasDashDamage)
            {
                this.ApplyHits(0f, relay);
                return;
            }

            if ((!this.isEnabled || this.damage <= 0f) && bonus <= 0f)
            {
                return;
            }

            this.ApplyHits(bonus, null);
        }

        private void ApplyHits(float bonus, IFixedDamageRelicRelay relay)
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

                if (relay != null && relay.TryApplyDashHit(target, this))
                {
                    continue;
                }

                var amount = BackstabDamage.Resolve(this, target, (this.isEnabled ? this.damage : 0f) + bonus);
                target.Health.TakeDamage(this, amount, this.Type);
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
