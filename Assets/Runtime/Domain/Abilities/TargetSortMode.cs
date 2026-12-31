namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Abilities
{
    public enum TargetSortMode
    {
        None = 0,
        ClosestToAimOrigin = 1,
        LowestHealthFraction = 2,
        HighestMissingHealth = 3,
        LowestAbsoluteHealth = 4,
        Random = 5,
    }
}
