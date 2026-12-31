namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Vitals.Sustain
{
    public interface ISustainOnKillRelay
    {
        void Add(float health, float mana);

        void Clear();
    }
}