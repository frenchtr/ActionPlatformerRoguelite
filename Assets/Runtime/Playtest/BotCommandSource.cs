using TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Playtest
{
    /// <summary>
    /// Command source the watch session writes each frame. Edges clear after one consume
    /// so a second physics step in the same frame does not double-jump or double-attack.
    /// </summary>
    public sealed class BotCommandSource : CharacterCommandSource
    {
        private CharacterCommand pending;

        public void SetCommand(CharacterCommand command)
        {
            this.pending = command;
        }

        protected override CharacterCommand OnConsume()
        {
            var command = this.pending;
            this.pending.JumpDown = false;
            this.pending.DashDown = false;
            this.pending.AttackDown = false;
            this.pending.AbilityDown = false;
            this.pending.BlockDown = false;
            this.pending.InteractDown = false;
            return command;
        }
    }
}
