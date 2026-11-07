using TravisRFrench.ActionPlatformerRoguelite.Runtime.Stats;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience
{
    public interface IExperience
    {
        int Level { get; }
        IStat Current { get; }
        IStat Required { get; }

        void Gain(IExperienceSource source, float amount);
        void Reset();

        float GetPercentage()
        {
            return this.Required.Value > 0f ? this.Current.Value / this.Required.Value : 0f;
        }
    }
}
