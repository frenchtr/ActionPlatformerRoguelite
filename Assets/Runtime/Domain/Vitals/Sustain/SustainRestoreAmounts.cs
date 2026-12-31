using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Mana;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain
{
    public readonly struct SustainRestoreAmounts
    {
        public SustainRestoreAmounts(float health, float mana)
        {
            this.Health = health;
            this.Mana = mana;
        }

        public float Health { get; }

        public float Mana { get; }
    }
}