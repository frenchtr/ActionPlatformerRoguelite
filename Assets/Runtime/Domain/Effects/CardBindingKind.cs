namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Where a card placeholder reads its live number.
    /// </summary>
    public enum CardBindingKind
    {
        Effect = 0,
        AbilityOutput = 1,
        Stat = 2,
        RankValue = 3,
        StatBefore = 4,
        StatAfter = 5,
        LiveManaStrikeCost = 6,
        Rank = 7,
    }
}
