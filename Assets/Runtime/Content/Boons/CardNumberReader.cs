using TravisRFrench.ActionPlatformerRoguelite.Content.Effects;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Effects;

namespace TravisRFrench.ActionPlatformerRoguelite.Content.Boons
{
    /// <summary>
    /// Reads the authored card number from an effect template.
    /// </summary>
    public static class CardNumberReader
    {
        public static bool TryRead(EffectTemplate template, int slot, out float value)
        {
            value = 0f;
            if (template == null)
            {
                return false;
            }

            if (template is IFixedDamageCard card)
            {
                value = card.CardValue;
                return true;
            }

            switch (template)
            {
                case ModifyStatEffectTemplate modifyStat:
                    value = modifyStat.Value;
                    return true;
                case ModifyKeywordEffectTemplate modifyKeyword:
                    value = modifyKeyword.Value;
                    return true;
                case ReduceAbilityCooldownEffectTemplate cooldown:
                    value = cooldown.Amount;
                    return true;
                case ReduceAbilityCostEffectTemplate cost:
                    value = cost.Amount;
                    return true;
                case ReduceAttackRecoveryEffectTemplate recovery:
                    value = recovery.Amount;
                    return true;
                case ReduceAttackWindupEffectTemplate windup:
                    value = windup.Amount;
                    return true;
                case ReduceBackstepCooldownEffectTemplate backstep:
                    value = backstep.Amount;
                    return true;
                case ReduceBlockChipEffectTemplate chip:
                    value = chip.Amount;
                    return true;
                case HealEffectTemplate heal:
                    value = heal.Amount;
                    return true;
                case RestoreManaEffectTemplate mana:
                    value = mana.Amount;
                    return true;
                case AddArrowLifetimeEffectTemplate arrows:
                    value = arrows.Amount;
                    return true;
                case AddAttackActiveDurationEffectTemplate active:
                    value = active.Amount;
                    return true;
                case AddDashContactDamageEffectTemplate dashDamage:
                    value = dashDamage.Amount;
                    return true;
                case AddDefenseWindowGraceEffectTemplate grace:
                    value = grace.Amount;
                    return true;
                case AddHealthRegenEffectTemplate healthRegen:
                    value = healthRegen.HealthPerSecond;
                    return true;
                case AddIncomingDamageReductionEffectTemplate reduction:
                    value = reduction.ReductionFraction;
                    return true;
                case AddManaRegenEffectTemplate manaRegen:
                    value = manaRegen.ManaPerSecond;
                    return true;
                case AddManaStrikeCostEffectTemplate manaStrike:
                    value = manaStrike.Amount;
                    return true;
                case AddParryRangeEffectTemplate parry:
                    value = parry.Amount;
                    return true;
                case AddRiposteMultiplierEffectTemplate riposte:
                    value = riposte.Amount;
                    return true;
                case AddTapDamageFractionEffectTemplate tap:
                    value = tap.Amount;
                    return true;
                case AddWeaponHitboxSizeEffectTemplate hitbox:
                    value = hitbox.Amount;
                    return true;
                case AddWeaponReachEffectTemplate reach:
                    value = reach.Amount;
                    return true;
                case AdjustDashTuningEffectTemplate dash:
                    value = dash.Amount;
                    return true;
                case AdjustJumpTuningEffectTemplate jump:
                    value = jump.Amount;
                    return true;
                case RegisterManaStrikeHitEffectTemplate registerMana:
                    value = registerMana.BaseCost;
                    return true;
                case RegisterSustainOnKillEffectTemplate kill:
                    value = slot == 1 ? kill.ManaAmount : kill.HealthAmount;
                    return true;
                case RegisterSustainOnWeaponHitEffectTemplate hit:
                    value = slot == 1 ? hit.ManaAmount : hit.HealthAmount;
                    return true;
                case RegisterFixedDamageTriggerEffectTemplate trigger:
                    if (slot == 1)
                    {
                        value = trigger.Radius;
                        return true;
                    }

                    if (slot == 2)
                    {
                        value = trigger.QuietSeconds;
                        return true;
                    }

                    value = trigger.CardValue;
                    return true;
                case DealDamageEffectTemplate deal:
                    value = deal.CardValue;
                    return true;
                case SpendHealthEffectTemplate spend:
                    value = spend.CardValue;
                    return true;
                case DamageMitigatorEffectTemplate mitigator:
                    value = slot == 1 ? mitigator.MitigationAmount : mitigator.MitigationPercentage;
                    return true;
                default:
                    return false;
            }
        }

        public static bool TryReadModifyStat(
            EffectTemplate template,
            out ModifyStatEffectTemplate modifyStat)
        {
            modifyStat = template as ModifyStatEffectTemplate;
            return modifyStat != null;
        }
    }
}
