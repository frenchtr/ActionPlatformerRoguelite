namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake
{
    /// <summary>
    /// Relative weight of the enemy involved in a hit. Boss &gt; Elite &gt; Normal.
    /// </summary>
    public enum ScreenShakeEnemyTier
    {
        None = 0,
        Normal = 1,
        Elite = 2,
        Boss = 3,
    }
}
