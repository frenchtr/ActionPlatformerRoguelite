namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Sustain
{
    public interface ISustainOnWeaponHitRelay
    {
        void Add(float health, float mana);

        void Clear();
    }
}