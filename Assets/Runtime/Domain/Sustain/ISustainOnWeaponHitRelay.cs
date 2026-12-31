namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Sustain
{
    public interface ISustainOnWeaponHitRelay
    {
        void Add(float health, float mana);

        void Clear();
    }
}