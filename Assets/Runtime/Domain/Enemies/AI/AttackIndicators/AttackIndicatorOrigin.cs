namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Enemies.AI.AttackIndicators
{
    /// <summary>
    /// Which side of the outer hitbox the inner fill starts from (attack source / arrival direction).
    /// </summary>
    public enum AttackIndicatorOrigin
    {
        Center = 0,
        Left = 1,
        Right = 2,
        Bottom = 3,
        Top = 4,
        Back = 5,
        Forward = 6,
    }
}
