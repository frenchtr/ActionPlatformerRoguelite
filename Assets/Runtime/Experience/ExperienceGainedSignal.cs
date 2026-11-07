namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience
{
    public class ExperienceGainedSignal
    {
        public IExperienceSource Source { get; init; }
        public IHasExperience Target { get; init; }
        public float Amount { get; init; }
    }
}
