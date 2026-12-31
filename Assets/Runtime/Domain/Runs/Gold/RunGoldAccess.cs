namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs.Gold
{
    /// <summary>
    /// Domain query for the in-run Gold wallet. Runs binds the wallet; Shop, HUD,
    /// enemy drops, room-clear grants, and Rewards read it here instead of the player body.
    /// </summary>
    public static class RunGoldAccess
    {
        private static IGoldWallet wallet;
        private static IGoldBalanceSource balance;

        public static IGoldWallet Wallet => wallet;

        public static IGoldBalanceSource Balance =>
            balance ?? wallet as IGoldBalanceSource;

        public static void Bind(IGoldWallet gold, IGoldBalanceSource source = null)
        {
            wallet = gold;
            balance = source ?? gold as IGoldBalanceSource;
        }

        public static void Unbind(IGoldWallet gold)
        {
            if (!ReferenceEquals(wallet, gold))
            {
                return;
            }

            wallet = null;
            balance = null;
        }

        public static void Clear()
        {
            wallet = null;
            balance = null;
        }
    }
}
