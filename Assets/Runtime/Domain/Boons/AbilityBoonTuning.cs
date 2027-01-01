using TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Applies verb-tuning Passive Boons to the equipped Ability's delivery.
    /// </summary>
    public static class AbilityBoonTuning
    {
        public static void Apply(GameObject owner, BoonRuleId rule)
        {
            if (owner == null || rule == BoonRuleId.None)
            {
                return;
            }

            var root = ResolveAbilityRoot(owner);

            switch (rule)
            {
                case BoonRuleId.SecondShade:
                    FindOnAbility<ChargeCost>(root)?.AddMaxCharges(1);
                    break;
                case BoonRuleId.IronShackle:
                    var grappleStun = FindOnAbility<GrappleDelivery>(root);
                    if (grappleStun != null)
                    {
                        grappleStun.StunDuration += 1f;
                    }

                    break;
                case BoonRuleId.ComeAlong:
                    var grapplePull = FindOnAbility<GrappleDelivery>(root);
                    if (grapplePull != null)
                    {
                        grapplePull.PullSpeed += 10f;
                    }

                    break;
                case BoonRuleId.Crater:
                    var skyfall = FindOnAbility<SkyfallDelivery>(root);
                    if (skyfall != null)
                    {
                        skyfall.ImpactRadius += 1.2f;
                    }

                    break;
                case BoonRuleId.Scatter:
                    var knock = FindOnAbility<SkyfallKnockbackEffect>(root);
                    if (knock != null)
                    {
                        knock.KnockDistance += 1.6f;
                        knock.KnockHeight += 0.4f;
                    }

                    break;
                case BoonRuleId.Encore:
                    var waltz = FindOnAbility<FlickeringWaltzDelivery>(root);
                    if (waltz != null)
                    {
                        waltz.StrikeCount += 4;
                    }

                    break;
                case BoonRuleId.LongRoll:
                    var thunderLength = FindOnAbility<RollingThunderDelivery>(root);
                    if (thunderLength != null)
                    {
                        thunderLength.MaxSegments += 8;
                    }

                    break;
                case BoonRuleId.ForkedLightning:
                    var thunderWidth = FindOnAbility<RollingThunderDelivery>(root);
                    if (thunderWidth != null)
                    {
                        var size = thunderWidth.SegmentSize;
                        thunderWidth.SegmentSize = new Vector3(size.x * 1.45f, size.y * 1.25f, size.z);
                    }

                    break;
                case BoonRuleId.Afterclap:
                    var thunderHold = FindOnAbility<RollingThunderDelivery>(root);
                    if (thunderHold != null)
                    {
                        thunderHold.MaxActive += 1;
                    }

                    break;
            }
        }

        public static void ReadyAbility(GameObject owner)
        {
            if (owner == null)
            {
                return;
            }

            var caster = owner.GetComponent<AbilityCasterModule>()
                ?? owner.GetComponentInParent<AbilityCasterModule>();
            caster?.ResetCooldown();
            FindOnAbility<ChargeCost>(ResolveAbilityRoot(owner))?.GrantCharge();
        }

        private static GameObject ResolveAbilityRoot(GameObject owner)
        {
            var caster = owner.GetComponent<AbilityCasterModule>()
                ?? owner.GetComponentInParent<AbilityCasterModule>();
            caster?.Initialize();
            var ability = caster != null ? caster.ActiveAbility : null;
            return ability != null ? ability.gameObject : owner;
        }

        private static T FindOnAbility<T>(GameObject root) where T : Component
        {
            if (root == null)
            {
                return null;
            }

            var found = root.GetComponent<T>() ?? root.GetComponentInChildren<T>(true);
            if (found != null)
            {
                return found;
            }

            var owner = root.GetComponentInParent<AbilityCasterModule>();
            return owner != null ? owner.GetComponentInChildren<T>(true) : null;
        }
    }
}
