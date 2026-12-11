namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    /// <summary>
    /// In-run economy ports: gold wallet and shop stock lifetime.
    /// Meta currency lives under MetaProgression, not here.
    /// </summary>
    public interface IRunEconomy
    {
        IGoldWallet GoldWallet { get; }

        void ClearShopStock();
    }
}
