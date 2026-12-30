namespace TravisRFrench.ActionPlatformerRoguelite.Infrastructure.TimelineAnimation
{
    /// <summary>
    /// One clip's contribution to an animated property for the current evaluation.
    /// </summary>
    public readonly struct AnimationContribution<T> where T : struct
    {
        public AnimationContribution(T value, float weight, BlendMode blendMode)
        {
            this.Value = value;
            this.Weight = weight;
            this.BlendMode = blendMode;
        }

        public T Value { get; }

        public float Weight { get; }

        public BlendMode BlendMode { get; }
    }
}
