using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Health;
using TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    /// <summary>
    /// Attack in the air dives onto grounded enemies (APR-243). The landing is a hit, then a short recovery.
    /// </summary>
    public sealed class PlungeModule : CharacterModule
    {
        public const float DiveSpeed = 26f;
        public const float ForwardSpeed = 4f;
        public const float DamageMultiplier = 1.6f;
        public const float RecoverySeconds = 0.3f;
        public const float MaxDiveSeconds = 1.2f;

        private static readonly Collider[] Hits = new Collider[16];

        private bool diving;
        private bool recovering;
        private float diveTime;
        private float recoverTime;
        private int facing = 1;
        private WeaponModule weapon;

        public override int Priority => 28;

        public bool IsPlunging => this.diving || this.recovering;

        public bool IsBusy => this.IsPlunging;

        public override void BeforeUpdate(CharacterSimulationContext context)
        {
            if (this.diving)
            {
                this.AdvanceDive(context);
            }
            else if (this.recovering)
            {
                this.recoverTime -= context.DeltaTime;
                if (this.recoverTime <= 0f)
                {
                    this.recovering = false;
                }
            }
            else
            {
                this.TryBegin(context);
            }

            if (!this.IsBusy)
            {
                return;
            }

            context.SuppressAttack = true;
            context.SuppressLocomotion = true;
            context.LockFacing = true;
            context.FacingSign = this.facing;
            if (this.diving)
            {
                context.SuppressGravity = true;
            }
        }

        public override void ContributeVelocity(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (this.diving)
            {
                velocity.x = this.facing * ForwardSpeed;
                velocity.y = -DiveSpeed;
                velocity.z = 0f;
                return;
            }

            if (this.recovering)
            {
                velocity = Vector3.zero;
            }
        }

        private void TryBegin(CharacterSimulationContext context)
        {
            if (context.SuppressAttack
                || !context.Command.AttackDown
                || context.Motor.IsStableOnGround
                || this.WeaponIsBusy())
            {
                return;
            }

            this.facing = context.FacingSign < 0 ? -1 : 1;
            this.diving = true;
            this.diveTime = 0f;
        }

        private void AdvanceDive(CharacterSimulationContext context)
        {
            this.diveTime += context.DeltaTime;
            var landed = context.Motor.IsStableOnGround;
            if (!landed && this.diveTime < MaxDiveSeconds)
            {
                return;
            }

            if (landed)
            {
                this.Strike();
            }

            this.diving = false;
            this.recovering = true;
            this.recoverTime = RecoverySeconds;
        }

        private bool WeaponIsBusy()
        {
            var equipped = this.Weapon();
            if (equipped == null)
            {
                return false;
            }

            if (equipped.IsDrawing || equipped.UsesBow)
            {
                return true;
            }

            return equipped.ActiveAbility != null && equipped.ActiveAbility.State != AbilityState.Idle;
        }

        private WeaponModule Weapon()
        {
            if (this.weapon == null)
            {
                this.weapon = this.GetComponent<WeaponModule>();
            }

            return this.weapon;
        }

        private void Strike()
        {
            var source = this.Weapon();
            if (source is not IDamageSource damageSource)
            {
                return;
            }

            var effect = source.GetComponentInChildren<SwingDamageEffect>(true);
            var amount = (effect != null ? effect.Damage : 0f) * DamageMultiplier;
            if (amount <= 0f)
            {
                return;
            }

            var center = this.transform.position + new Vector3(this.facing * 0.9f, 0.7f, 0f);
            var count = Physics.OverlapBoxNonAlloc(
                center,
                new Vector3(0.75f, 0.7f, 0.55f),
                Hits,
                Quaternion.identity,
                ~0,
                QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                Hits[i] = null;
                if (hit == null || hit.transform.IsChildOf(this.transform))
                {
                    continue;
                }

                var target = hit.GetComponentInParent<IHasHealth>();
                if (target?.Health == null || target.Health.Current.Value <= 0f)
                {
                    continue;
                }

                target.Health.TakeDamage(damageSource, amount, null);
            }
        }
    }
}
