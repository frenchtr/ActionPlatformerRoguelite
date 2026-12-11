using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Builds a weapon root with defense on the root and the swing pipeline on a child.
    /// </summary>
    public static class WeaponCast
    {
        public const string SwingChildName = "Swing";

        public const string ShotChildName = "Shot";

        public static Ability.Ability Populate(GameObject host)
        {
            if (host.GetComponent<WeaponDefense>() == null)
            {
                host.AddComponent<WeaponDefense>();
            }

            var swing = FindOrCreateSwing(host);
            var ability = swing.GetComponent<Ability.Ability>() ?? swing.AddComponent<Ability.Ability>();
            if (swing.GetComponent<PressTrigger>() == null)
            {
                swing.AddComponent<PressTrigger>();
            }

            if (swing.GetComponent<SuppressedCondition>() == null)
            {
                swing.AddComponent<SuppressedCondition>();
            }

            if (swing.GetComponent<FacingAim>() == null)
            {
                swing.AddComponent<FacingAim>();
            }

            if (swing.GetComponent<ForwardBoxResolver>() == null)
            {
                swing.AddComponent<ForwardBoxResolver>();
            }

            if (swing.GetComponent<ActiveWindowDelivery>() == null)
            {
                swing.AddComponent<ActiveWindowDelivery>();
            }

            if (swing.GetComponent<TimedWindup>() == null)
            {
                swing.AddComponent<TimedWindup>();
            }

            if (swing.GetComponent<TimedRecovery>() == null)
            {
                swing.AddComponent<TimedRecovery>();
            }

            if (swing.GetComponent<SwingDamageEffect>() == null)
            {
                swing.AddComponent<SwingDamageEffect>();
            }

            if (swing.GetComponent<SwingFeedback>() == null)
            {
                swing.AddComponent<SwingFeedback>();
            }

            if (swing.GetComponent<ImpactShakeEffect>() == null)
            {
                swing.AddComponent<ImpactShakeEffect>();
            }

            ability.AutoBindFromSiblings();
            return ability;
        }

        public static Ability.Ability PopulateBow(GameObject host)
        {
            if (host.GetComponent<WeaponDefense>() == null)
            {
                host.AddComponent<WeaponDefense>();
            }

            var shot = FindOrCreateChild(host, ShotChildName);
            var ability = shot.GetComponent<Ability.Ability>() ?? shot.AddComponent<Ability.Ability>();
            if (shot.GetComponent<ChargeOnHoldTrigger>() == null)
            {
                shot.AddComponent<ChargeOnHoldTrigger>();
            }

            if (shot.GetComponent<SuppressedCondition>() == null)
            {
                shot.AddComponent<SuppressedCondition>();
            }

            if (shot.GetComponent<FacingAim>() == null)
            {
                shot.AddComponent<FacingAim>();
            }

            if (shot.GetComponent<InstantDelivery>() == null)
            {
                shot.AddComponent<InstantDelivery>();
            }

            if (shot.GetComponent<TimedRecovery>() == null)
            {
                shot.AddComponent<TimedRecovery>();
            }

            if (shot.GetComponent<BowLooseEffect>() == null)
            {
                shot.AddComponent<BowLooseEffect>();
            }

            if (shot.GetComponent<BowDrawFeedback>() == null)
            {
                shot.AddComponent<BowDrawFeedback>();
            }

            if (shot.GetComponent<BowDrawManeuver>() == null)
            {
                shot.AddComponent<BowDrawManeuver>();
            }

            if (shot.GetComponent<ImpactShakeEffect>() == null)
            {
                shot.AddComponent<ImpactShakeEffect>();
            }

            if (shot.GetComponent<BowShot>() == null)
            {
                shot.AddComponent<BowShot>();
            }

            if (shot.GetComponent<BowPresentation>() == null)
            {
                shot.AddComponent<BowPresentation>();
            }

            if (shot.GetComponent<BowFeedbackAudio>() == null)
            {
                shot.AddComponent<BowFeedbackAudio>();
            }

            ability.AutoBindFromSiblings();
            return ability;
        }

        /// <summary>
        /// Stamps the charged bow. It cannot parry or block, so equipping it
        /// replaces a sword's defense instead of leaving that defense on.
        /// </summary>
        public static void ApplyBow(GameObject host)
        {
            var ability = PopulateBow(host);
            var shot = ability.gameObject;
            shot.GetComponent<ChargeOnHoldTrigger>().SetMaxChargeSeconds(0.75f);
            shot.GetComponent<TimedRecovery>().SetDuration(0.35f);

            var bowShot = shot.GetComponent<BowShot>();
            bowShot.FullDamage = 30f;
            bowShot.MinDamageFraction = 0.35f;
            bowShot.DamageByDraw = AnimationCurve.Linear(0f, bowShot.MinDamageFraction, 1f, 1f);
            bowShot.MinSpeed = 16f;
            bowShot.MaxSpeed = 48f;
            bowShot.TapDropAcceleration = 12f;
            bowShot.Lifetime = 0.6f;
            bowShot.HitboxSize = new Vector3(0.4f, 0.4f, 0.6f);
            shot.GetComponent<ImpactShakeEffect>().Force = 0.35f;

            var defense = host.GetComponent<WeaponDefense>();
            defense.SetParryRange(0f);
            defense.SetChipDamageFraction(1f);
            ability.AutoBindFromSiblings();
        }

        public static void ApplyProfile(GameObject host, WeaponProfile profile)
        {
            var ability = Populate(host);
            var swing = ability.gameObject;

            swing.GetComponent<TimedWindup>().SetDuration(profile.WindupDuration);
            swing.GetComponent<ActiveWindowDelivery>().SetDuration(profile.ActiveDuration);
            swing.GetComponent<TimedRecovery>().SetDuration(profile.RecoveryDuration);

            var damage = swing.GetComponent<SwingDamageEffect>();
            damage.Damage = profile.Damage;
            damage.RiposteMultiplier = profile.RiposteMultiplier;

            var resolver = swing.GetComponent<ForwardBoxResolver>();
            resolver.HitboxSize = profile.HitboxSize;
            resolver.ForwardOffset = profile.ForwardOffset;

            swing.GetComponent<ImpactShakeEffect>().Force = profile.ImpactShake;

            var heavy = swing.GetComponent<HeavySwing>() ?? swing.AddComponent<HeavySwing>();
            heavy.Stamp(profile);

            var defense = host.GetComponent<WeaponDefense>();
            defense.SetParryRange(profile.ParryRange);
            defense.SetChipDamageFraction(profile.ChipDamageFraction);

            ability.AutoBindFromSiblings();
        }

        private static GameObject FindOrCreateSwing(GameObject host)
        {
            return FindOrCreateChild(host, SwingChildName);
        }

        private static GameObject FindOrCreateChild(GameObject host, string childName)
        {
            var existing = host.transform.Find(childName);
            if (existing != null)
            {
                return existing.gameObject;
            }

            var child = new GameObject(childName);
            child.transform.SetParent(host.transform, false);
            return child;
        }
    }
}
