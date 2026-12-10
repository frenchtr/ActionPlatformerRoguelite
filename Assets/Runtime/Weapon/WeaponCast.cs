using TravisRFrench.ActionPlatformerRoguelite.Runtime.Ability;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Weapon
{
    /// <summary>
    /// Adds the weapon cast components. The player instance is saved from this list.
    /// </summary>
    public static class WeaponCast
    {
        public static Ability.Ability Populate(GameObject host)
        {
            var ability = host.GetComponent<Ability.Ability>() ?? host.AddComponent<Ability.Ability>();
            if (host.GetComponent<PressTrigger>() == null)
            {
                host.AddComponent<PressTrigger>();
            }

            if (host.GetComponent<SuppressedCondition>() == null)
            {
                host.AddComponent<SuppressedCondition>();
            }

            if (host.GetComponent<FacingAim>() == null)
            {
                host.AddComponent<FacingAim>();
            }

            if (host.GetComponent<ForwardBoxResolver>() == null)
            {
                host.AddComponent<ForwardBoxResolver>();
            }

            if (host.GetComponent<ActiveWindowDelivery>() == null)
            {
                host.AddComponent<ActiveWindowDelivery>();
            }

            if (host.GetComponent<TimedRecovery>() == null)
            {
                host.AddComponent<TimedRecovery>();
            }

            if (host.GetComponent<SwingDamageEffect>() == null)
            {
                host.AddComponent<SwingDamageEffect>();
            }

            if (host.GetComponent<SwingFeedback>() == null)
            {
                host.AddComponent<SwingFeedback>();
            }

            if (host.GetComponent<ImpactShakeEffect>() == null)
            {
                host.AddComponent<ImpactShakeEffect>();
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
    }
}
