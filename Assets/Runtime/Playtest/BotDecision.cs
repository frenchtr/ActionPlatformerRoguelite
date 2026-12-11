using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Playtest
{
    public enum BotDecisionKind
    {
        None,
        Dodge,
        Fight,
        Descend,
        Interact,
        Navigate,
    }

    /// <summary>
    /// One choice the playtest bot made, and the branch reason that produced it.
    /// </summary>
    public readonly struct BotDecision
    {
        public BotDecision(BotDecisionKind kind, string reason, CharacterCommand command)
        {
            this.Kind = kind;
            this.Reason = reason ?? string.Empty;
            this.Command = command;
        }

        public BotDecisionKind Kind { get; }

        public string Reason { get; }

        public CharacterCommand Command { get; }
    }
}
