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
            var ability = host.GetComponent<Ability.Ability>() ?? host.AddComponent<Ability.Ability>();
            if (host.GetComponent<ChargeOnHoldTrigger>() == null)
            {
                host.AddComponent<ChargeOnHoldTrigger>();
            }

            if (host.GetComponent<SuppressedCondition>() == null)
            {
                host.AddComponent<SuppressedCondition>();
            }

            if (host.GetComponent<FacingAim>() == null)
            {
                host.AddComponent<FacingAim>();
            }

            if (host.GetComponent<InstantDelivery>() == null)
            {
                host.AddComponent<InstantDelivery>();
            }

            if (host.GetComponent<TimedRecovery>() == null)
            {
                host.AddComponent<TimedRecovery>();
            }

            if (host.GetComponent<BowLooseEffect>() == null)
            {
                host.AddComponent<BowLooseEffect>();
            }

            if (host.GetComponent<BowDrawFeedback>() == null)
            {
                host.AddComponent<BowDrawFeedback>();
            }

            if (host.GetComponent<ImpactShakeEffect>() == null)
            {
                host.AddComponent<ImpactShakeEffect>();
            }

            if (host.GetComponent<BowShot>() == null)
            {
                host.AddComponent<BowShot>();
            }

            if (host.GetComponent<BowPresentation>() == null)
            {
                host.AddComponent<BowPresentation>();
            }

            if (host.GetComponent<BowFeedbackAudio>() == null)
            {
                host.AddComponent<BowFeedbackAudio>();
            }

            if (host.GetComponent<BowHeldProps>() == null)
            {
                host.AddComponent<BowHeldProps>();
            }

            ability.AutoBindFromSiblings();
            return ability;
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

            var defense = host.GetComponent<WeaponDefense>();
            defense.SetParryRange(profile.ParryRange);
            defense.SetChipDamageFraction(profile.ChipDamageFraction);

            ability.AutoBindFromSiblings();
        }

        private static GameObject FindOrCreateSwing(GameObject host)
        {
            var existing = host.transform.Find(SwingChildName);
            if (existing != null)
            {
                return existing.gameObject;
            }

            var swing = new GameObject(SwingChildName);
            swing.transform.SetParent(host.transform, false);
            return swing;
        }
    }
}
