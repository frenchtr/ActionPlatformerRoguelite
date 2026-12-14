using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Spawns one arrow from the committed aim and charge. Delivery stays instant so the cast can recover.
    /// </summary>
    public sealed class BowLooseEffect : MonoBehaviour, IAbilityEffect
    {
        public void Apply(AbilityContext context)
        {
            var shot = this.GetComponent<BowShot>();
            if (shot == null || context?.Owner == null)
            {
                return;
            }

            var charge = Mathf.Clamp01(context.ChargeLevel);
            var weapon = context.Owner.GetComponent<WeaponModule>()
                ?? context.Owner.GetComponentInParent<WeaponModule>();
            var damage = (weapon != null ? weapon.Damage.Value : 0f)
                * shot.DamageFraction(charge);
            var direction = context.AimData.Direction.sqrMagnitude > 0.0001f
                ? context.AimData.Direction.normalized
                : Vector3.right;
            // The shaft is centered on the aim point. Leave that point at the tail so the
            // arrow starts in front of the body instead of running back through the head.
            var origin = context.AimData.Origin + (direction * 0.65f);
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
                Source = weapon,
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
