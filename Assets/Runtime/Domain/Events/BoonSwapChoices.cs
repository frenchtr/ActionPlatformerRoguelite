namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Events
{
    /// <summary>
    /// Copy for the Broker. The trade line names both boons. The empty line does not.
    /// </summary>
    public static class BoonSwapChoices
    {
        public const string SacrificeToken = "{sacrifice}";

        public const string ReplacementToken = "{replacement}";

        public const string Line = "Give me {sacrifice}. Take {replacement}.";

        public const string Prompt = "Trade";

        public const string Accept = "Accept";

        public const string AcceptReply = "Done.";

        public const string Leave = "Leave";

        public const string LeaveReply = "Then keep it.";

        public const string NothingLine = "You have nothing I can trade.";
    }
}
