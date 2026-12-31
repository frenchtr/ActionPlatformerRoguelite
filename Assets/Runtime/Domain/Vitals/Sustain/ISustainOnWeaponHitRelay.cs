namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain
{
    public interface ISustainOnWeaponHitRelay
    {
        void Add(float health, float mana);

        void Clear();
    }
}