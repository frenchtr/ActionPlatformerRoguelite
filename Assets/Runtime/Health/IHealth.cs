using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Health
{
    public interface IHealth
    {
        IStat Current { get; }
        IStat Maximum { get; }
        
        void TakeDamage(IDamageSource source, float amount, IDamageType type);
        void Heal(IHealingSource source, float amount);
        void Reset();
        
        float GetPercentage()
        {
            return this.Maximum.Value > 0f ? this.Current.Value / this.Maximum.Value : 0f;
        }
    }
}
