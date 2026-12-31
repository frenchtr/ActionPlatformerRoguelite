namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Sustain
{
    public interface ISustainOnKillRelay
    {
        void Add(float health, float mana);

        void Clear();
    }
}