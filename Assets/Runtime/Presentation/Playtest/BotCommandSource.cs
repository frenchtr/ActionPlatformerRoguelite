using TravisRFrench.ActionPlatformerRoguelite.Domain.PlayerCharacter;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Presentation.Playtest
{
    /// <summary>
    /// Command source the watch session writes each frame. Stays disabled until
    /// <see cref="BotSession.Begin"/> explicitly enables it. Edges clear after one
    /// consume so a second physics step in the same frame does not double-fire.
    /// </summary>
    public sealed class BotCommandSource : CharacterCommandSource
    {
        private CharacterCommand pending;

        private void Awake()
        {
            // Bot drive is opt-in. A leftover component must not steal input.
            this.enabled = false;
        }

        public void SetCommand(CharacterCommand command)
        {
            this.pending = command;
        }

        protected override CharacterCommand OnConsume()
        {
            var command = this.pending;
            this.pending.JumpDown = false;
            this.pending.DashDown = false;
            this.pending.BackstepDown = false;
            this.pending.AttackDown = false;
            this.pending.AbilityDown = false;
            this.pending.BlockDown = false;
            this.pending.InteractDown = false;
            return command;
        }
    }
}
