namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Boons
{
    /// <summary>
    /// Which equipped weapon may be offered a card. A taken card stays after a swap
    /// and goes quiet when the weapon no longer has the verb.
    /// </summary>
    public enum WeaponOfferFilter
    {
        Any = 0,
        MeleeOnly = 1,
        BowOnly = 2,
    }
}
