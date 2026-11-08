namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Gold
{
    public interface IGoldWallet
    {
        int Balance { get; }

        void Add(int amount);

        bool TrySpend(int amount);

        void ResetBalance();
    }
}
