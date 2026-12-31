using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Weapons
{
    /// <summary>
    /// Spawns one arrow from the committed aim and charge. Delivery stays instant so the cast can recover.
    /// </summary>
    public sealed class BowLooseEffect : MonoBehaviour, IAbilityEffect
    {
        public void Apply(AbilityContext context)
        {
            this.Loose(context, 1f, null);
        }

        /// <summary>
        /// One arrow from this bow. <paramref name="damageScale"/> is for an owner that is not the player weapon,
        /// such as a ranged enemy. The player passes 1 and lets <see cref="WeaponModule"/> carry boons.
        /// <paramref name="source"/> overrides the damage source when the owner has no weapon module.
        /// </summary>
        public void Loose(AbilityContext context, float damageScale, IDamageSource source)
        {
            var shot = this.GetComponent<BowShot>();
            if (shot == null || context?.Owner == null)
            {
                return;
            }

            var charge = Mathf.Clamp01(context.ChargeLevel);
            var weapon = context.Owner.GetComponent<WeaponModule>()
                ?? context.Owner.GetComponentInParent<WeaponModule>();
            var full = weapon != null ? weapon.Damage.Value : shot.FullDamage;
            var damage = full * shot.DamageFraction(charge) * Mathf.Max(0f, damageScale);
            var direction = context.AimData.Direction.sqrMagnitude > 0.0001f
                ? context.AimData.Direction.normalized
                : Vector3.right;
            // The projectile sits on the fletching. Put that nock at the bow, clear of the chest.
            var origin = context.AimData.Origin + (direction * 0.85f);
            var shake = this.GetComponent<ImpactShakeEffect>();
            var audio = this.GetComponent<BowFeedbackAudio>();
            audio?.PlayRelease();
            ArrowProjectile.Spawn(new ArrowLaunch
            {
                Origin = origin,
                Direction = direction,
                Speed = Mathf.Lerp(shot.MinSpeed, shot.MaxSpeed, charge),
                DropAcceleration = shot.TapDropAcceleration * (1f - charge),
                Lifetime = shot.Lifetime,
                Damage = damage,
                HitboxSize = shot.HitboxSize,
                HitMask = shot.HitMask,
                Owner = context.Owner.transform,
                Source = source ?? weapon,
                ShakeForce = shake != null ? shake.Force * charge : 0f,
                Bus = shake != null ? shake.SignalBus : null,
                Audio = audio != null ? audio.Playback : null,
                ImpactCue = audio != null ? audio.ImpactCue : null,
                SurfaceCue = audio != null ? audio.SurfaceCue : null,
                Visual = shot.ArrowVisual,
                Pierces = charge >= 1f,
            });
        }
    }
}
