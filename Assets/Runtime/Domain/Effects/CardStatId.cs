namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Effects
{
    /// <summary>
    /// Stat a card binding can read. Player stats and keyword layers share this list.
    /// </summary>
    public enum CardStatId
    {
        Might = 0,
        AttackPower = 1,
        AbilityPower = 2,
        AbilityRadius = 3,
        MaximumHealth = 4,
        MaximumMana = 5,
        MoveSpeed = 6,
        Bleed = 7,
        XpGain = 8,
        GoldGain = 9,
        ShopPrice = 10,
    }
}
