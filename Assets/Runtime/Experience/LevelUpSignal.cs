namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Experience
{
    public class LevelUpSignal
    {
        public IHasExperience Target { get; init; }
        public int PreviousLevel { get; init; }
        public int NewLevel { get; init; }
    }
}
