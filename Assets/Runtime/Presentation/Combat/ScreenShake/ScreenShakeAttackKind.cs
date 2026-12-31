namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Combat.ScreenShake
{
    /// <summary>
    /// Attack-family base for hit shake. Derived from the damage source when possible.
    /// </summary>
    public enum ScreenShakeAttackKind
    {
        None = 0,
        IncomingContact = 1,
        IncomingStrike = 2,
        IncomingGeneric = 3,
        OutgoingHit = 4,
        TimedBlock = 5,
        ParryDeflect = 6,
    }
}
