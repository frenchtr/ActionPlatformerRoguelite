namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold
{
    public interface IGoldWallet
    {
        int Balance { get; }

        void Add(int amount);

        bool TrySpend(int amount);

        void Reset();
    }
}
