namespace TravisRFrench.ActionPlatformerRoguelite.Application.Rewards
{
    /// <summary>
    /// Bound Rewards grant entry. Events and Dialogs ask Rewards here.
    /// The Event NPC does not hold RewardService.
    /// </summary>
    public static class RewardsAccess
    {
        private static IRewards rewards;

        public static IRewards Current => rewards;

        public static void Bind(IRewards value)
        {
            rewards = value;
        }

        public static void Unbind(IRewards value)
        {
            if (ReferenceEquals(rewards, value))
            {
                rewards = null;
            }
        }
    }
}
