namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Optional absolute Rank value passed to an effect list. Assets with relative
    /// ranks pass <see cref="None"/> so effects use their authored amounts.
    /// </summary>
    public readonly struct EffectRank
    {
        public static readonly EffectRank None = default;

        public EffectRank(float value)
        {
            this.HasValue = true;
            this.Value = value;
        }

        public bool HasValue { get; }

        public float Value { get; }
    }
}
