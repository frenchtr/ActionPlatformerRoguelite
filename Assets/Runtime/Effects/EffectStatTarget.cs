namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Effects
{
    /// <summary>
    /// Which gameplay stat an effect should resolve on the subject.
    /// </summary>
    public enum EffectStatTarget
    {
        MoveSpeed = 0,
        MaximumHealth = 1,
        WeaponDamage = 2,
        MaximumMana = 3,
        AbilityDamage = 4,
        AbilityRadius = 5,
        XpGainMultiplier = 6,
        GoldGainMultiplier = 7,
        ShopPriceMultiplier = 8,
    }
}
