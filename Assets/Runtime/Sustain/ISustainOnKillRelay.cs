namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Sustain
{
    public interface ISustainOnKillRelay
    {
        void Add(float health, float mana);

        void Clear();
    }
}