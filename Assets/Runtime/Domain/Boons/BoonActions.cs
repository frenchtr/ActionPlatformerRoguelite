using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Boons
{
    /// <summary>
    /// Side effects a rule asks the body to perform. Tests use the base, which pays mana.
    /// </summary>
    public class BoonActions
    {
        public virtual bool SpendMana(float amount)
        {
            return amount > 0f;
        }

        public virtual void RestoreMana(float amount)
        {
        }

        public virtual void Heal(float amount)
        {
        }

        public virtual void Damage(IHasHealth target, float amount)
        {
        }

        public virtual void ApplyDot(IHasHealth target, string conditionId, float bonusPerSecond)
        {
        }

        public virtual void ShrinkMaxHealth(float amount)
        {
        }

        public virtual void ReadyDash()
        {
        }

        public virtual void SetDashCooldown(float seconds)
        {
        }

        public virtual void SetDashInvulnerability(float seconds)
        {
        }

        public virtual void AddHealthRegen(float perSecond)
        {
        }

        public virtual void AddMoveSpeed(float amount)
        {
        }

        public virtual void Reflect(IDamageSource source, float amount)
        {
        }

        public virtual void RefundAirJump()
        {
        }

        public virtual void ShortenRecovery()
        {
        }

        public virtual void LengthenRecovery()
        {
        }

        public virtual void ReduceParryRange(float amount)
        {
        }

        public virtual void SealAbility()
        {
        }

        public virtual void AddAbilityCooldown(float seconds)
        {
        }

        public virtual IHasHealth PickRandomEnemy()
        {
            return null;
        }

        public virtual void ReadyAbility()
        {
        }

        public virtual void AddAbilityChargeCap(int amount)
        {
        }

        public virtual void TuneEquippedAbility(BoonRuleId rule)
        {
        }

        public virtual bool SuppressManaRegen { get; set; }

        public virtual bool SuppressDashDamage { get; set; }

        public virtual float DashContactBonus { get; set; }
    }
}
